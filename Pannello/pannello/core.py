"""Nucleo del pannello: configurazione, processo del server di gioco, API interna, statistiche, backup."""
from __future__ import annotations

import asyncio
import collections
import datetime as dt
import glob
import json
import logging
import os
import secrets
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
    "backup_da_tenere": 20,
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
class Gioco:
    """Avvia e ferma il server di gioco (mono AdventuresServer.exe) come processo figlio del pannello."""

    def __init__(self, cfg: Config):
        self.cfg = cfg
        self.proc: asyncio.subprocess.Process | None = None
        self.righe: collections.deque = collections.deque(maxlen=5000)
        self.n_riga = 0
        self.stato = "spento"           # spento | avvio | acceso | arresto
        self.avviato_il: float | None = None
        self.ultimo_codice: int | None = None
        self.arresto_voluto = False
        self.token = self._token()
        self._lettore = None
        self._fifo_task = None
        self.ps = None
        self.crash: list[float] = []
        self.su_avvio = None               # richiamata dal pannello (statistiche) a ogni avvio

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
        with open(path, "w") as f:
            f.write(t)
        os.chmod(path, 0o600)
        return t

    def riga(self, src: str, testo: str):
        self.n_riga += 1
        self.righe.append({"n": self.n_riga, "ts": time.time(), "src": src, "testo": testo.rstrip()})
        log.info("[%s] %s", src, testo.rstrip())          # anche nel journal: journalctl -u ultima-pannello

    @property
    def acceso(self) -> bool:
        return self.proc is not None and self.proc.returncode is None

    async def avvia(self):
        if self.acceso:
            raise RuntimeError("il server di gioco è già acceso")
        exe = os.path.join(self.cfg["server_dir"], "AdventuresServer.exe")
        argv = [self.cfg["mono"], "--server", exe, "-service"]
        env = dict(os.environ)
        env["PATH"] = os.path.dirname(self.cfg["mono"]) + ":" + env.get("PATH", "")
        self.riga("pannello", "avvio del server di gioco")
        self.arresto_voluto = False
        self.stato = "avvio"
        self.proc = await asyncio.create_subprocess_exec(
            *argv, cwd=self.cfg["server_dir"], env=env, stdin=asyncio.subprocess.PIPE,
            stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.STDOUT, start_new_session=True)
        self.avviato_il = time.time()
        self.ps = psutil.Process(self.proc.pid) if psutil else None
        if self.ps:
            self.ps.cpu_percent(None)
        self._lettore = asyncio.create_task(self._leggi(self.proc))

    async def _leggi(self, proc):
        try:
            while True:
                raw = await proc.stdout.readline()
                if not raw:
                    break
                t = raw.decode("utf-8", errors="replace")
                self.riga("gioco", t)
                if self.stato == "avvio" and t.startswith("Listening:"):
                    self.stato = "acceso"
        finally:
            code = await proc.wait()
            self.ultimo_codice = code
            self.stato = "spento"
            self.avviato_il = None
            self.ps = None
            if self.arresto_voluto:
                self.riga("pannello", "server di gioco spento (mondo salvato)")
            else:
                self.riga("pannello", f"server di gioco terminato inaspettatamente (codice {code})")
                ora = time.time()
                self.crash = [t for t in self.crash if ora - t < 600] + [ora]
                if self.cfg.get("riavvio_automatico", True) and len(self.crash) <= 3:
                    self.riga("pannello", "riavvio automatico tra 15 secondi")
                    asyncio.get_running_loop().call_later(15, lambda: asyncio.ensure_future(self._riavvio_dopo_crash()))
                elif len(self.crash) > 3:
                    self.riga("pannello", "troppi crash in 10 minuti: riavvio automatico sospeso, controlla la console")

    async def _riavvio_dopo_crash(self):
        if self.acceso or self.arresto_voluto:
            return
        try:
            await self.avvia()
            if self.su_avvio:
                self.su_avvio()
        except Exception as e:
            self.riga("pannello", f"riavvio automatico non riuscito: {e}")

    async def comando(self, testo: str):
        if not self.acceso or self.proc.stdin is None:
            raise RuntimeError("il server di gioco è spento")
        self.riga("console", "> " + testo)
        self.proc.stdin.write((testo.strip() + "\n").encode("utf-8"))
        await self.proc.stdin.drain()

    async def ferma(self):
        if not self.acceso:
            return
        self.arresto_voluto = True
        self.stato = "arresto"
        self.riga("pannello", "arresto: salvataggio del mondo e chiusura")
        try:
            await self.comando("shutdown")      # la console del server salva e termina
        except Exception:
            pass
        try:
            await asyncio.wait_for(self.proc.wait(), self.cfg["stop_timeout_s"])
        except asyncio.TimeoutError:
            self.riga("pannello", "il server non si è chiuso in tempo: SIGTERM")
            try:
                os.killpg(self.proc.pid, signal.SIGTERM)
                await asyncio.wait_for(self.proc.wait(), 20)
            except (ProcessLookupError, asyncio.TimeoutError):
                try:
                    os.killpg(self.proc.pid, signal.SIGKILL)
                except ProcessLookupError:
                    pass
        if self._lettore:
            await asyncio.gather(self._lettore, return_exceptions=True)

    def risorse(self) -> dict:
        if not self.ps:
            return {}
        try:
            with self.ps.oneshot():
                return {"cpu": self.ps.cpu_percent(None), "ram_mb": self.ps.memory_info().rss / 1048576}
        except Exception:
            return {}

    # ---- console tramite named pipe (ultima-console, backup notturno)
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
                    if r.strip() and self.acceso:
                        await self.comando(r.strip())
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
        cur = self.db.execute("INSERT INTO avvii(inizio) VALUES(?)", (int(time.time()),))
        self.avvio_id = cur.lastrowid
        self.db.commit()

    def fine_avvio(self, codice, voluto):
        if self.avvio_id:
            self.db.execute("UPDATE avvii SET fine=?, codice=?, voluto=? WHERE id=?", (int(time.time()), codice, int(voluto), self.avvio_id))
            self.db.commit()
            self.avvio_id = None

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

    def registro(self, n=200):
        return [{"ts": t, "utente": u, "ip": ip, "azione": a, "dettagli": json.loads(d or "{}"), "esito": e}
                for t, u, ip, a, d, e in self.db.execute(
                    "SELECT ts,utente,ip,azione,dettagli,esito FROM registro ORDER BY id DESC LIMIT ?", (n,))]


# ---------------------------------------------------------------------------------------- backup
class Backup:
    def __init__(self, cfg: Config):
        self.cfg = cfg
        os.makedirs(cfg["backup_dir"], exist_ok=True)

    def elenco(self) -> list[dict]:
        out = []
        for p in sorted(glob.glob(os.path.join(self.cfg["backup_dir"], "*.tar.gz")), key=os.path.getmtime, reverse=True):
            st = os.stat(p)
            out.append({"nome": os.path.basename(p), "byte": st.st_size, "data": int(st.st_mtime)})
        return out

    def crea(self, etichetta: str = "manuale") -> str:
        nome = f"salvataggi-{dt.datetime.now():%Y%m%d-%H%M%S}-{etichetta}.tar.gz"
        dest = os.path.join(self.cfg["backup_dir"], nome)
        with tarfile.open(dest + ".parziale", "w:gz") as t:
            t.add(os.path.join(self.cfg["server_dir"], "Saves"), arcname="Saves")
        os.replace(dest + ".parziale", dest)
        elenco = self.elenco()
        for vecchio in elenco[self.cfg["backup_da_tenere"]:]:
            os.remove(os.path.join(self.cfg["backup_dir"], vecchio["nome"]))
        return nome

    def percorso(self, nome: str) -> str:
        nome = os.path.basename(nome)
        p = os.path.join(self.cfg["backup_dir"], nome)
        if not nome.endswith(".tar.gz") or not os.path.isfile(p):
            raise FileNotFoundError(nome)
        return p

    def ripristina(self, nome: str) -> str:
        p = self.percorso(nome)
        saves = os.path.join(self.cfg["server_dir"], "Saves")
        parcheggio = os.path.join(self.cfg["server_dir"], f"Saves-prima-del-ripristino-{dt.datetime.now():%Y%m%d-%H%M%S}")
        with tarfile.open(p, "r:gz") as t:
            membri = [m for m in t.getmembers() if m.name == "Saves" or m.name.startswith("Saves/")]
            if not membri:
                raise ValueError("l'archivio non contiene la cartella Saves")
            for m in membri:
                if m.name.startswith("/") or ".." in m.name.split("/") or m.issym() or m.islnk():
                    raise ValueError("archivio non sicuro")
            os.rename(saves, parcheggio)
            t.extractall(self.cfg["server_dir"], members=membri)
        return os.path.basename(parcheggio)
