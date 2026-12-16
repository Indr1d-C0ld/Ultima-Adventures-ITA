"""Nucleo del pannello: configurazione, processo del server di gioco, API interna, statistiche, backup."""
from __future__ import annotations

import asyncio
import collections
import datetime as dt
import fcntl
import glob
import json
import logging
import os
import re
import secrets
import shutil
import signal
import sqlite3
import tarfile
import time

import aiohttp

try:
    import psutil
except ImportError:  # facoltativo: solo per CPU e memoria del processo
    psutil = None

log = logging.getLogger("pannello")

PREDEFINITI = {
    "http_host": "0.0.0.0",
    "http_port": 8095,
    "base_path": "",                       # es. "/ultima-adventures" se servito dietro Apache
    "server_dir": "/opt/ultima-adventures/Server",
    "mono": "/opt/ultima-adventures/mono/bin/mono",
    "api_porta": 2595,
    "porta_gioco": 2593,
    "fifo": "/opt/ultima-adventures/console.fifo",
    "backup_dir": "/var/backups/ultima-adventures",
    "backup_da_tenere": 20,               # per etichetta (pannello, manuale, ...)
    "backup_notturni_da_tenere": 14,
    "data_dir": "",                        # vuoto = <pannello>/data
    "mappe_dir": "",                       # vuoto = <pannello>/mappe
    "campionamento_s": 60,
    "stop_timeout_s": 150,
    "avvio_automatico": True,              # il gioco parte con il pannello (anche al boot); false = acceso a richiesta
    "riavvio_automatico": True,            # dopo un crash riavvia il gioco (al massimo 3 volte in 10 minuti)
    "indirizzo_pubblico": "",
}


class Config(dict):
    def __init__(self, path: str):
        super().__init__(PREDEFINITI)
        self.path = path
        if os.path.exists(path):
            with open(path, encoding="utf-8") as f:
                self.update(json.load(f))
        base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
        self.base = base
        self.data_dir = self["data_dir"] or os.path.join(base, "data")
        self.mappe_dir = self["mappe_dir"] or os.path.join(base, "mappe")
        os.makedirs(self.data_dir, exist_ok=True)


# ---------------------------------------------------------------------------------------- server di gioco
PREFISSO_USCITA = "[pannello-uscita] "      # riga scritta dal gioco (PannelloSupervisione.cs) prima di uscire
_SEPARATORI = {"\x85", "\u2028", "\u2029"}


def comando_vietato(testo: str) -> str | None:
    """Controlla un comando per la console del gioco (pannello e FIFO). Restituisce il motivo del rifiuto o None.
    Un a capo dentro il comando ne farebbe due righe: "help" + a capo + "shutdown nosave" spegneva il mondo."""
    if any(ord(c) < 32 or ord(c) == 127 or c in _SEPARATORI for c in testo):
        return "il comando non può contenere a capo o caratteri di controllo"
    parole = testo.strip().lower().split()
    prima = parole[0] if parole else ""
    if prima in ("shutdown", "restart"):
        return "per spegnere o riavviare usa i pulsanti del pannello"
    if prima == "pages":
        return "le richieste di aiuto si gestiscono dalla pagina Aiuto del pannello"
    return None


class Gioco:
    """Avvia e ferma il server di gioco (mono AdventuresServer.exe) come processo figlio del pannello.
    Un solo processo alla volta: avvio, arresto e riavvio passano da un unico lock e lo stato cambia prima di
    ogni attesa. Il gioco parte con UA_PANNELLO=1: un riavvio o uno spegnimento chiesto dall'interno del gioco
    scrive una riga di servizio ed esce senza lanciare copie; il pannello decide se riavviarlo."""

    def __init__(self, cfg: Config):
        self.cfg = cfg
        self.proc: asyncio.subprocess.Process | None = None
        self.righe: collections.deque = collections.deque(maxlen=5000)
        self.n_riga = 0
        self.stato = "spento"           # spento | avvio | acceso | arresto
        self.avviato_il: float | None = None
        self.ultimo_codice: int | None = None
        self.arresto_voluto = False
        self.uscita_richiesta: str | None = None   # "arresto" | "riavvio", annunciata dal gioco
        self.token = self._token()
        self.lock = asyncio.Lock()
        self._lettore = None
        self._riavvio_task: asyncio.Task | None = None
        self.riavvio_previsto: float | None = None
        self.ps = None
        self.crash: list[float] = []
        self.crash_totali = 0               # dall'avvio del pannello (per il bot Telegram)
        self.ultimo_crash: float | None = None
        self.riavvio_sospeso = False        # troppi crash: il pannello ha smesso di riavviare
        self.api = None                    # ApiGioco, per l'arresto senza console
        self.su_avvio = None               # richiamate dal pannello (statistiche)
        self.su_fine = None

    def _token(self) -> str:
        path = os.path.join(self.cfg["server_dir"], "Data", "pannello-token.txt")
        try:
            with open(path) as f:
                t = f.read().strip()
            if len(t) >= 16:
                return t
        except OSError:
            pass
        t = secrets.token_hex(24)
        fd = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600)
        with os.fdopen(fd, "w") as f:
            f.write(t)
        return t

    def riga(self, src: str, testo: str):
        self.n_riga += 1
        self.righe.append({"n": self.n_riga, "ts": time.time(), "src": src, "testo": testo.rstrip()})
        log.info("[%s] %s", src, testo.rstrip())          # anche nel journal: journalctl -u ultima-pannello

    @property
    def acceso(self) -> bool:
        return self.proc is not None and self.proc.returncode is None

    # ---- comandi pubblici: un'operazione alla volta
    async def avvia(self):
        async with self.lock:
            await self._avvia()

    async def ferma(self) -> bool:
        async with self.lock:
            return await self._ferma()

    async def riavvia(self):
        async with self.lock:
            await self._ferma()
            await asyncio.sleep(2)
            await self._avvia()

    def annulla_riavvio(self):
        t, self._riavvio_task, self.riavvio_previsto = self._riavvio_task, None, None
        if t and not t.done() and t is not asyncio.current_task():
            t.cancel()

    # ---- da chiamare con il lock preso
    async def _avvia(self):
        self.annulla_riavvio()
        if self.acceso or self.stato != "spento":
            raise RuntimeError("il server di gioco è già acceso" if self.acceso else f"operazione in corso ({self.stato})")
        exe = os.path.join(self.cfg["server_dir"], "AdventuresServer.exe")
        argv = [self.cfg["mono"], "--server", exe, "-service"]
        env = dict(os.environ)
        env["PATH"] = os.path.dirname(self.cfg["mono"]) + ":" + env.get("PATH", "")
        env["UA_PANNELLO"] = "1"
        self.stato = "avvio"
        self.arresto_voluto = False
        self.uscita_richiesta = None
        self.riavvio_sospeso = False

        self.riga("pannello", "avvio del server di gioco")
        try:
            self.proc = await asyncio.create_subprocess_exec(
                *argv, cwd=self.cfg["server_dir"], env=env, stdin=asyncio.subprocess.PIPE,
                stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.STDOUT, start_new_session=True)
        except Exception:
            self.stato = "spento"
            raise
        self.avviato_il = time.time()
        self.ps = psutil.Process(self.proc.pid) if psutil else None
        if self.ps:
            self.ps.cpu_percent(None)
        if self.su_avvio:
            try:
                self.su_avvio()
            except Exception:
                log.exception("su_avvio")
        self._lettore = asyncio.create_task(self._leggi(self.proc))

    async def _ferma(self) -> bool:
        """Salva il mondo e spegne il gioco. Restituisce True se il gioco ha confermato il salvataggio."""
        self.annulla_riavvio()
        if not self.acceso:
            return True
        self.arresto_voluto = True
        self.stato = "arresto"
        self.riga("pannello", "arresto: salvataggio del mondo e chiusura")
        chiesto = False
        if self.api is not None:          # prima via API: non dipende dallo stato della console
            r = await self.api.chiama("arresta", post={})
            chiesto = bool(r.get("ok"))
        if not chiesto:
            try:
                await self._scrivi("shutdown")
            except Exception:
                pass
        proc = self.proc
        try:
            await asyncio.wait_for(proc.wait(), self.cfg["stop_timeout_s"])
        except asyncio.TimeoutError:
            self.riga("pannello", "il server non si è chiuso in tempo: SIGTERM")
            try:
                os.killpg(proc.pid, signal.SIGTERM)
                await asyncio.wait_for(proc.wait(), 20)
            except (ProcessLookupError, asyncio.TimeoutError):
                try:
                    os.killpg(proc.pid, signal.SIGKILL)
                except ProcessLookupError:
                    pass
        if self._lettore:
            await asyncio.gather(self._lettore, return_exceptions=True)
        return self.uscita_richiesta == "arresto"

    async def _leggi(self, proc):
        try:
            while True:
                raw = await proc.stdout.readline()
                if not raw:
                    break
                t = raw.decode("utf-8", errors="replace")
                self.riga("gioco", t)
                if t.startswith(PREFISSO_USCITA):
                    u = t[len(PREFISSO_USCITA):].strip()
                    if u in ("arresto", "riavvio"):
                        self.uscita_richiesta = u
                        if not self.arresto_voluto:
                            self.stato = "arresto"
                elif self.stato == "avvio" and t.startswith("Listening:"):
                    self.stato = "acceso"
        finally:
            code = await proc.wait()
            self.ultimo_codice = code
            self.stato = "spento"
            self.avviato_il = None
            self.ps = None
            u = self.uscita_richiesta
            voluto = self.arresto_voluto or u is not None
            if self.su_fine:
                try:
                    self.su_fine(code, voluto)
                except Exception:
                    log.exception("su_fine")
            if self.arresto_voluto:
                self.riga("pannello", "server di gioco spento (mondo salvato)" if u == "arresto" else
                          "server di gioco spento SENZA conferma del salvataggio: controlla la console e i backup")
            elif u == "riavvio":
                self.riga("pannello", "riavvio chiesto dall'interno del gioco: riparte tra 3 secondi")
                self._pianifica_riavvio(3)
            elif u == "arresto":
                self.riga("pannello", "server di gioco spento dall'interno del gioco (mondo salvato)")
            else:
                self.riga("pannello", f"server di gioco terminato inaspettatamente (codice {code})")
                ora = time.time()
                self.crash = [t for t in self.crash if ora - t < 600] + [ora]
                self.crash_totali += 1
                self.ultimo_crash = ora
                self.riavvio_sospeso = len(self.crash) > 3
                if self.cfg.get("riavvio_automatico", True) and len(self.crash) <= 3:
                    self.riga("pannello", "riavvio automatico tra 15 secondi")
                    self._pianifica_riavvio(15)
                elif len(self.crash) > 3:
                    self.riga("pannello", "troppi crash in 10 minuti: riavvio automatico sospeso, controlla la console")

    def _pianifica_riavvio(self, secondi: float):
        self.annulla_riavvio()
        self.riavvio_previsto = time.time() + secondi
        self._riavvio_task = asyncio.get_running_loop().create_task(self._riavvio_dopo(secondi))

    async def _riavvio_dopo(self, secondi: float):
        await asyncio.sleep(secondi)
        async with self.lock:
            if self._riavvio_task is not asyncio.current_task():
                return                     # annullato mentre aspettava il lock
            self._riavvio_task = self.riavvio_previsto = None
            if self.acceso or self.stato != "spento":
                return
            try:
                await self._avvia()
            except Exception as e:
                self.riga("pannello", f"riavvio automatico non riuscito: {e}")

    async def _scrivi(self, testo: str):
        if not self.acceso or self.proc.stdin is None:
            raise RuntimeError("il server di gioco è spento")
        if "\n" in testo or "\r" in testo:
            raise ValueError("comando su più righe")
        self.riga("console", "> " + testo)
        self.proc.stdin.write((testo.strip() + "\n").encode("utf-8"))
        await self.proc.stdin.drain()

    async def comando(self, testo: str):
        """Comando dalla console del pannello o dalla FIFO: filtrato."""
        motivo = comando_vietato(testo)
        if motivo:
            raise ValueError(motivo)
        if self.stato != "acceso" and self.stato != "avvio":
            raise RuntimeError("il server di gioco è spento" if not self.acceso else f"operazione in corso ({self.stato})")
        await self._scrivi(testo.strip())

    def risorse(self) -> dict:
        if not self.ps:
            return {}
        try:
            with self.ps.oneshot():
                return {"cpu": self.ps.cpu_percent(None), "ram_mb": self.ps.memory_info().rss / 1048576}
        except Exception:
            return {}

    # ---- console tramite named pipe (ultima-console)
    async def ascolta_fifo(self):
        path = self.cfg["fifo"]
        if not path:
            return
        try:
            if not os.path.exists(path):
                os.mkfifo(path, 0o600)
        except OSError as e:
            log.warning("fifo non disponibile: %s", e)
            return
        loop = asyncio.get_running_loop()
        while True:
            try:
                righe = await loop.run_in_executor(None, _leggi_fifo, path)
                for r in righe:
                    r = r.strip()
                    if not r:
                        continue
                    motivo = comando_vietato(r)
                    if motivo:
                        self.riga("pannello", f"comando dalla FIFO rifiutato ({motivo}): {r[:80]}")
                    elif self.acceso:
                        await self.comando(r)
            except asyncio.CancelledError:
                raise
            except Exception as e:
                log.warning("fifo: %s", e)
                await asyncio.sleep(2)


def _leggi_fifo(path):
    with open(path, encoding="utf-8", errors="replace") as f:   # si blocca finché qualcuno scrive
        return f.read().splitlines()


# ---------------------------------------------------------------------------------------- API interna del gioco
class ApiGioco:
    def __init__(self, cfg: Config, gioco: Gioco):
        self.cfg, self.gioco = cfg, gioco
        self.sessione: aiohttp.ClientSession | None = None

    async def _s(self):
        if self.sessione is None or self.sessione.closed:
            self.sessione = aiohttp.ClientSession(timeout=aiohttp.ClientTimeout(total=20))
        return self.sessione

    async def chiama(self, percorso: str, params: dict | None = None, post: dict | None = None) -> dict:
        if not self.gioco.acceso:
            return {"ok": False, "errore": "il server di gioco è spento", "spento": True}
        url = f"http://127.0.0.1:{self.cfg['api_porta']}/{percorso}"
        s = await self._s()
        try:
            if post is not None:
                r = await s.post(url, params=params, data={k: str(v) for k, v in post.items()}, headers={"X-Token": self.gioco.token})
            else:
                r = await s.get(url, params=params, headers={"X-Token": self.gioco.token})
            async with r:
                return await r.json(content_type=None)
        except (aiohttp.ClientError, asyncio.TimeoutError, json.JSONDecodeError) as e:
            return {"ok": False, "errore": "il server di gioco non risponde (" + type(e).__name__ + ")", "non_pronto": True}


# ---------------------------------------------------------------------------------------- statistiche
class Statistiche:
    def __init__(self, cfg: Config):
        self.db = sqlite3.connect(os.path.join(cfg.data_dir, "pannello.db"))
        self.db.executescript("""
        CREATE TABLE IF NOT EXISTS campioni (ts INTEGER PRIMARY KEY, online INTEGER, staff INTEGER, mobili INTEGER,
            oggetti INTEGER, account INTEGER, ram_mb REAL, cpu REAL, cps REAL, equilibrio INTEGER);
        CREATE TABLE IF NOT EXISTS sessioni (id INTEGER PRIMARY KEY, serial INTEGER, nome TEXT, account TEXT,
            inizio INTEGER, fine INTEGER);
        CREATE TABLE IF NOT EXISTS avvii (id INTEGER PRIMARY KEY, inizio INTEGER, fine INTEGER, codice INTEGER, voluto INTEGER);
        CREATE TABLE IF NOT EXISTS registro (id INTEGER PRIMARY KEY, ts INTEGER, utente TEXT, ip TEXT, azione TEXT,
            dettagli TEXT, esito TEXT);
        CREATE INDEX IF NOT EXISTS i_sess_fine ON sessioni(fine);
        """)
        self.db.commit()
        self.aperte: dict[int, int] = {}      # serial -> id sessione
        self.avvio_id: int | None = None
        self._chiudi_rimaste_aperte()

    def _chiudi_rimaste_aperte(self):
        """Righe rimaste aperte da un pannello interrotto: si chiudono all'ultimo campione noto (non ad «adesso»,
        altrimenti le ore di server acceso crescerebbero all'infinito)."""
        for tab, col in (("avvii", "inizio"), ("sessioni", "inizio")):
            self.db.execute(f"""UPDATE {tab} SET fine = MAX({col}, COALESCE((SELECT MAX(ts) FROM campioni
                                WHERE campioni.ts >= {tab}.{col}), {col})) WHERE fine IS NULL""")
        self.db.commit()

    def registra(self, utente, ip, azione, dettagli, esito):
        self.db.execute("INSERT INTO registro(ts,utente,ip,azione,dettagli,esito) VALUES(?,?,?,?,?,?)",
                        (int(time.time()), utente, ip, azione, json.dumps(dettagli, ensure_ascii=False), esito))
        self.db.commit()

    def campione(self, stato: dict, risorse: dict):
        self.db.execute("INSERT OR REPLACE INTO campioni VALUES(?,?,?,?,?,?,?,?,?,?)", (
            int(time.time()), stato.get("online", 0), stato.get("staff_online", 0), stato.get("mobili"), stato.get("oggetti"),
            stato.get("account"), risorse.get("ram_mb", stato.get("memoria_processo_mb")), risorse.get("cpu"),
            stato.get("cicli_al_secondo"), stato.get("equilibrio")))
        self.db.execute("DELETE FROM campioni WHERE ts < ?", (int(time.time()) - 400 * 86400,))
        self.db.commit()

    def aggiorna_sessioni(self, giocatori: list[dict]):
        now = int(time.time())
        presenti = {g["serial"]: g for g in giocatori}
        for serial, sid in list(self.aperte.items()):
            if serial not in presenti:
                self.db.execute("UPDATE sessioni SET fine=? WHERE id=?", (now, sid))
                del self.aperte[serial]
        for serial, g in presenti.items():
            if serial not in self.aperte:
                cur = self.db.execute("INSERT INTO sessioni(serial,nome,account,inizio,fine) VALUES(?,?,?,?,NULL)",
                                      (serial, g.get("nome"), g.get("account"), now))
                self.aperte[serial] = cur.lastrowid
        self.db.commit()

    def chiudi_tutto(self):
        now = int(time.time())
        self.db.execute("UPDATE sessioni SET fine=? WHERE fine IS NULL", (now,))
        if self.avvio_id:
            self.db.execute("UPDATE avvii SET fine=? WHERE id=? AND fine IS NULL", (now, self.avvio_id))
        self.aperte.clear()
        self.db.commit()

    def avvio(self):
        if self.avvio_id:                  # un avvio precedente non chiuso: lo si chiude ora
            self.fine_avvio(None, False)
        cur = self.db.execute("INSERT INTO avvii(inizio) VALUES(?)", (int(time.time()),))
        self.avvio_id = cur.lastrowid
        self.db.commit()

    def fine_avvio(self, codice, voluto):
        if self.avvio_id:
            self.db.execute("UPDATE avvii SET fine=?, codice=?, voluto=? WHERE id=?", (int(time.time()), codice, int(voluto), self.avvio_id))
            self.db.commit()
            self.avvio_id = None
        now = int(time.time())             # a gioco spento nessuno è collegato
        self.db.execute("UPDATE sessioni SET fine=? WHERE fine IS NULL", (now,))
        self.aperte.clear()
        self.db.commit()


    def serie(self, secondi: int, punti: int = 300) -> list[dict]:
        da = int(time.time()) - secondi
        righe = self.db.execute("SELECT ts,online,staff,mobili,oggetti,account,ram_mb,cpu,cps,equilibrio FROM campioni WHERE ts>=? ORDER BY ts", (da,)).fetchall()
        passo = max(1, len(righe) // punti)
        chiavi = ["ts", "online", "staff", "mobili", "oggetti", "account", "ram_mb", "cpu", "cps", "equilibrio"]
        out = []
        for i in range(0, len(righe), passo):
            blocco = righe[i:i + passo]
            r = dict(zip(chiavi, blocco[-1]))
            r["online"] = max(b[1] or 0 for b in blocco)      # picco nel blocco
            out.append(r)
        return out

    def riepilogo(self) -> dict:
        q = self.db.execute
        now = int(time.time())
        def uno(sql, *a):
            v = q(sql, a).fetchone()
            return v[0] if v and v[0] is not None else 0
        top = q("""SELECT nome, account, SUM(COALESCE(fine,?)-inizio) AS s, COUNT(*) FROM sessioni
                   GROUP BY serial ORDER BY s DESC LIMIT 15""", (now,)).fetchall()
        ore = q("""SELECT CAST(strftime('%H', inizio, 'unixepoch', 'localtime') AS INTEGER) h, COUNT(*) FROM sessioni GROUP BY h""").fetchall()
        giorni = q("""SELECT date(inizio,'unixepoch','localtime') d, COUNT(DISTINCT account), COUNT(*) FROM sessioni
                      WHERE inizio > ? GROUP BY d ORDER BY d""", (now - 60 * 86400,)).fetchall()
        avvii = q("SELECT inizio, fine, codice, voluto FROM avvii ORDER BY id DESC LIMIT 30").fetchall()
        return {
            "picco_online": uno("SELECT MAX(online) FROM campioni"),
            "picco_online_7g": uno("SELECT MAX(online) FROM campioni WHERE ts>?", now - 7 * 86400),
            "sessioni_totali": uno("SELECT COUNT(*) FROM sessioni"),
            "giocatori_distinti": uno("SELECT COUNT(DISTINCT account) FROM sessioni"),
            "ore_giocate": round(uno("SELECT SUM(COALESCE(fine,?)-inizio) FROM sessioni", now) / 3600, 1),
            "durata_media_min": round(uno("SELECT AVG(fine-inizio) FROM sessioni WHERE fine IS NOT NULL") / 60, 1),
            "ore_server_acceso": round(uno("SELECT SUM(COALESCE(fine,?)-inizio) FROM avvii", now) / 3600, 1),
            "piu_presenti": [{"nome": n, "account": a, "ore": round(s / 3600, 1), "sessioni": c} for n, a, s, c in top],
            "per_ora": {h: c for h, c in ore},
            "per_giorno": [{"giorno": d, "giocatori": g, "sessioni": s} for d, g, s in giorni],
            "avvii": [{"inizio": i, "fine": f, "codice": c, "voluto": v} for i, f, c, v in avvii],
        }

    def settimana(self, fine: int | None = None) -> dict:
        """Numeri degli ultimi 7 giorni per il bollettino: Equilibrio (inizio, fine, minimo, massimo, media),
        picco di giocatori online, avventurieri distinti e ore giocate."""
        fine = int(fine or time.time())
        inizio = fine - 7 * 86400
        q = self.db.execute
        eq = q("SELECT ts, equilibrio FROM campioni WHERE ts BETWEEN ? AND ? AND equilibrio IS NOT NULL ORDER BY ts",
               (inizio, fine)).fetchall()
        out = {"inizio": inizio, "fine": fine, "campioni": len(eq)}
        if eq:
            valori = [v for _, v in eq]
            out.update({"eq_inizio": valori[0], "eq_fine": valori[-1], "eq_min": min(valori), "eq_max": max(valori),
                        "eq_media": sum(valori) / len(valori)})
        r = q("SELECT MAX(online) FROM campioni WHERE ts BETWEEN ? AND ?", (inizio, fine)).fetchone()
        out["picco_online"] = r[0] or 0
        r = q("""SELECT COUNT(DISTINCT account), SUM(MIN(COALESCE(fine, ?), ?) - MAX(inizio, ?)) FROM sessioni
                 WHERE inizio < ? AND COALESCE(fine, ?) > ?""", (fine, fine, inizio, fine, fine, inizio)).fetchone()
        out["giocatori"] = r[0] or 0
        out["ore_giocate"] = round((r[1] or 0) / 3600, 1)
        return out

    def storico(self, account: str | None, serial: int | None, n: int = 200) -> list[dict]:
        """Le azioni del pannello su un account o su un personaggio (e le note di moderazione)."""
        cond, args = [], []
        if account:
            cond.append("lower(json_extract(dettagli, '$.account')) = lower(?)"); args.append(account)
        if serial:
            cond.append("CAST(json_extract(dettagli, '$.serial') AS INTEGER) = ?"); args.append(int(serial))
        if not cond:
            return []
        righe = self.db.execute(f"SELECT ts,utente,ip,azione,dettagli,esito FROM registro WHERE {' OR '.join(cond)} "
                                "ORDER BY id DESC LIMIT ?", (*args, n)).fetchall()
        return [{"ts": t, "utente": u, "ip": i, "azione": a, "dettagli": json.loads(d or "{}"), "esito": e}
                for t, u, i, a, d, e in righe]

    def registro(self, n=200):


        return [{"ts": t, "utente": u, "ip": ip, "azione": a, "dettagli": json.loads(d or "{}"), "esito": e}
                for t, u, ip, a, d, e in self.db.execute(
                    "SELECT ts,utente,ip,azione,dettagli,esito FROM registro ORDER BY id DESC LIMIT ?", (n,))]


# ---------------------------------------------------------------------------------------- backup
NOME_BACKUP = re.compile(r"^salvataggi-(\d{8})-(\d{4}|\d{6})(?:-([a-z0-9-]+))?\.tar\.gz$")


def etichetta_backup(nome: str) -> str | None:
    """Etichetta dal nome del file; i backup notturni hanno il nome senza etichetta (salvataggi-AAAAMMGG-HHMM.tar.gz)."""
    m = NOME_BACKUP.match(nome)
    if not m:
        return None
    return m.group(3) or "notturno"


def _impronta_cartella(path: str) -> tuple:
    """Elenco (file, dimensione, ora di modifica) e inode della cartella: se cambia durante il tar, l'archivio
    non è coerente (il gioco ha salvato o spostato Saves nel frattempo)."""
    voci = []
    for dp, _, fs in os.walk(path):
        for f in fs:
            st = os.stat(os.path.join(dp, f))
            voci.append((os.path.relpath(os.path.join(dp, f), path), st.st_size, st.st_mtime_ns))
    return os.stat(path).st_ino, tuple(sorted(voci))


class Backup:
    """Archivi .tar.gz della cartella Saves. Scritti come .parziale e rinominati solo se completi e verificati;
    la rotazione è separata per etichetta e cancella solo dopo un archivio riuscito. Un lock su file evita che
    il backup notturno (processo separato) e il pannello lavorino insieme."""

    def __init__(self, cfg: Config):
        self.cfg = cfg
        os.makedirs(cfg["backup_dir"], exist_ok=True)

    def da_tenere(self, etichetta: str) -> int:
        if etichetta == "notturno":
            return int(self.cfg.get("backup_notturni_da_tenere", 14))
        return int(self.cfg["backup_da_tenere"])

    def _lock(self):
        fd = os.open(os.path.join(self.cfg["backup_dir"], ".lock"), os.O_WRONLY | os.O_CREAT, 0o640)
        fcntl.flock(fd, fcntl.LOCK_EX)
        return fd

    def elenco(self) -> list[dict]:
        out = []
        for p in sorted(glob.glob(os.path.join(self.cfg["backup_dir"], "*.tar.gz")), key=os.path.getmtime, reverse=True):
            st = os.stat(p)
            out.append({"nome": os.path.basename(p), "byte": st.st_size, "data": int(st.st_mtime),
                        "etichetta": etichetta_backup(os.path.basename(p))})
        return out

    def crea(self, etichetta: str = "manuale", tentativi: int = 3) -> str:
        if not re.fullmatch(r"[a-z0-9-]+", etichetta):
            raise ValueError("etichetta non valida")
        fd = self._lock()
        try:
            for n in range(1, tentativi + 1):
                try:
                    return self._crea(etichetta)
                except _Incoerente:
                    if n == tentativi:
                        raise RuntimeError("i salvataggi sono cambiati durante la copia per 3 volte: backup non creato")
                    time.sleep(10)
        finally:
            os.close(fd)

    def _crea(self, etichetta: str) -> str:
        saves = os.path.join(self.cfg["server_dir"], "Saves")
        if not os.path.isfile(os.path.join(saves, "Accounts", "accounts.xml")):
            raise RuntimeError("cartella Saves incompleta (manca Accounts/accounts.xml): backup non creato")
        suffisso = "" if etichetta == "notturno" else f"-{etichetta}"
        nome = f"salvataggi-{dt.datetime.now():%Y%m%d-%H%M%S}{suffisso}.tar.gz"
        dest = os.path.join(self.cfg["backup_dir"], nome)
        parziale = dest + ".parziale"
        try:
            prima = _impronta_cartella(saves)
            fd = os.open(parziale, os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o640)
            with os.fdopen(fd, "wb") as f:
                with tarfile.open(fileobj=f, mode="w:gz", compresslevel=6) as t:   # 9 era 2-3 volte più lento
                    t.add(saves, arcname="Saves")
                f.flush()
                os.fsync(f.fileno())
            if _impronta_cartella(saves) != prima:
                raise _Incoerente()
            with tarfile.open(parziale, "r:gz") as t:          # verifica: l'archivio si legge ed è completo
                nomi = set(t.getnames())
            if "Saves/Accounts/accounts.xml" not in nomi:
                raise RuntimeError("archivio incompleto")
            os.chmod(parziale, 0o640)
            os.replace(parziale, dest)
        except BaseException:
            try:
                os.remove(parziale)
            except OSError:
                pass
            raise
        self.ruota(etichetta)
        return nome

    def ruota(self, etichetta: str):
        """Tiene gli ultimi N archivi della stessa etichetta (gli altri tipi non vengono toccati)."""
        stessi = [b for b in self.elenco() if b["etichetta"] == etichetta]
        for vecchio in stessi[self.da_tenere(etichetta):]:
            try:
                os.remove(os.path.join(self.cfg["backup_dir"], vecchio["nome"]))
            except OSError as e:
                log.warning("backup: impossibile cancellare %s: %s", vecchio["nome"], e)

    def percorso(self, nome: str) -> str:
        nome = os.path.basename(nome)
        p = os.path.join(self.cfg["backup_dir"], nome)
        if not nome.endswith(".tar.gz") or not os.path.isfile(p):
            raise FileNotFoundError(nome)
        return p

    def ripristina(self, nome: str) -> str:
        """Estrae l'archivio in una cartella temporanea e la verifica; solo allora mette da parte i salvataggi
        attuali e sposta al loro posto quelli estratti (due rinomine sullo stesso disco)."""
        p = self.percorso(nome)
        sd = self.cfg["server_dir"]
        saves = os.path.join(sd, "Saves")
        ora = f"{dt.datetime.now():%Y%m%d-%H%M%S}"
        parcheggio = os.path.join(sd, f"Saves-prima-del-ripristino-{ora}")
        tmp = os.path.join(sd, f".ripristino-{ora}")
        fd = self._lock()
        try:
            with tarfile.open(p, "r:gz") as t:
                membri = [m for m in t.getmembers() if m.name == "Saves" or m.name.startswith("Saves/")]
                if not membri:
                    raise ValueError("l'archivio non contiene la cartella Saves")
                for m in membri:
                    if m.name.startswith("/") or ".." in m.name.split("/") or not (m.isfile() or m.isdir()):
                        raise ValueError("archivio non sicuro")
                os.makedirs(tmp)
                try:
                    t.extractall(tmp, members=membri)
                    if not os.path.isfile(os.path.join(tmp, "Saves", "Accounts", "accounts.xml")):
                        raise ValueError("l'archivio non contiene Accounts/accounts.xml")
                except BaseException:
                    shutil.rmtree(tmp, ignore_errors=True)
                    raise
            if os.path.exists(saves):
                os.rename(saves, parcheggio)
            os.rename(os.path.join(tmp, "Saves"), saves)
            shutil.rmtree(tmp, ignore_errors=True)
        finally:
            os.close(fd)
        return os.path.basename(parcheggio)


class _Incoerente(Exception):
    pass


async def backup_coerente(gioco: Gioco, api: ApiGioco, backup: Backup, etichetta: str) -> str:
    """Backup con il gioco acceso: sospende i salvataggi automatici (che spostano l'intera cartella Saves),
    salva il mondo, archivia, riattiva i salvataggi. La sospensione scade comunque da sola nel gioco."""
    loop = asyncio.get_running_loop()
    sospesi = False
    if gioco.acceso:
        r = await api.chiama("salvataggi-automatici", post={"attivi": 0, "minuti": 15})
        sospesi = bool(r.get("ok"))
        if sospesi:
            r = await api.chiama("azione", post={"tipo": "salva"})
            if not r.get("ok"):
                await api.chiama("salvataggi-automatici", post={"attivi": 1})
                raise RuntimeError("salvataggio non riuscito: " + str(r.get("errore")))
    try:
        return await loop.run_in_executor(None, backup.crea, etichetta)
    finally:
        if sospesi:
            await api.chiama("salvataggi-automatici", post={"attivi": 1})


# ---------------------------------------------------------------------------------------- bollettino
MESI = ["gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno", "luglio", "agosto", "settembre",
        "ottobre", "novembre", "dicembre"]


def _descrivi_equilibrio(v: float) -> str:
    """Come la Panoramica del pannello: 0 = Ordine pieno, 100000 = Caos pieno."""
    if v > 90000:
        return "il Caos domina le terre"
    if v > 55000:
        return "il Caos sta vincendo"
    if v > 45000:
        return "l'equilibrio regge"
    if v > 20000:
        return "l'Ordine sta vincendo"
    return "l'Ordine regna sulle terre"


def testo_bollettino(s: dict, campione_bene: str | None, campione_male: str | None) -> tuple[str, str]:
    """Il bollettino settimanale: (testo per il messaggio del giorno, formato [*] di News.txt; testo semplice)."""
    a = dt.datetime.fromtimestamp(s["inizio"])
    b = dt.datetime.fromtimestamp(s["fine"] - 7 * 3600)   # il lunedì alle 6 chiude la settimana di domenica
    dal = "dall'" if a.day in (1, 8, 11) else "dal "
    periodo = (f"{dal}{a.day} al {b.day} {MESI[b.month - 1]}" if a.month == b.month
               else f"{dal}{a.day} {MESI[a.month - 1]} al {b.day} {MESI[b.month - 1]}")

    righe = []
    if s.get("campioni"):
        p = lambda v: f"{v / 1000:.0f}%"
        inizio, fine = s["eq_inizio"], s["eq_fine"]
        if fine - inizio > 3000:
            moto = "si è spostato verso il Caos"
        elif inizio - fine > 3000:
            moto = "si è spostato verso l'Ordine"
        else:
            moto = "è rimasto quasi fermo"
        righe.append(f"Questa settimana l'Equilibrio {moto}: da {p(inizio)} a {p(fine)} verso il Caos "
                     f"(minimo {p(s['eq_min'])}, massimo {p(s['eq_max'])}). Oggi {_descrivi_equilibrio(fine)}.")
        righe.append("Più il Caos prevale, più i mostri sono forti e l'oro cambia valore; gli avatar "
                     "dell'Equilibrio spostano la bilancia con le loro imprese.")
    else:
        righe.append("Questa settimana il mondo è rimasto spento: l'Equilibrio non si è mosso.")
    righe.append(f"Campione dell'Ordine: {campione_bene or 'nessuno'}. Campione del Caos: {campione_male or 'nessuno'}.")
    if s.get("giocatori"):
        righe.append(f"In gioco: {s['giocatori']} avventurier{'o' if s['giocatori'] == 1 else 'i'}, "
                     f"{str(s['ore_giocate']).replace('.', ',')} ore di avventura, al massimo {s['picco_online']} insieme.")
    else:
        righe.append("Nessun avventuriero in gioco questa settimana: le terre aspettano.")
    motd = "[*]Bollettino dell'Equilibrio\n" + f"Settimana {periodo}\n" + "\n".join(righe) + "\n"
    semplice = f"Bollettino dell'Equilibrio, settimana {periodo}\n\n" + "\n".join(righe)
    return motd, semplice
