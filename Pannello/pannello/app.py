"""Applicazione web del pannello di amministrazione di Ultima Adventures."""
from __future__ import annotations

import asyncio
import datetime as dt
import hashlib
import json
import logging
import math
import os
import platform
import secrets
import shutil
import time

from aiohttp import web

from . import auth
from .core import (ApiGioco, Backup, Config, Gioco, Statistiche, backup_coerente, comando_vietato, psutil,
                   testo_bollettino)

log = logging.getLogger("pannello")
COOKIE = "ua_pannello"
DURATA_SESSIONE = 12 * 3600
J = web.json_response
routes = web.RouteTableDef()


def _h(t: str) -> str:
    return hashlib.sha256(t.encode()).hexdigest()


def _ip(request) -> str:
    """IP del client. Dietro Apache (richiesta da 127.0.0.1) vale l'ULTIMA voce di X-Forwarded-For,
    quella aggiunta da Apache: le precedenti le può scrivere chiunque."""
    remoto = request.remote or "?"
    xff = request.headers.get("X-Forwarded-For", "")
    if xff and remoto in ("127.0.0.1", "::1"):
        return xff.split(",")[-1].strip() or remoto
    return remoto


# ------------------------------------------------------------------------------------------- sessioni
def _sessioni_path(app):
    return os.path.join(app["cfg"].data_dir, "sessioni.json")


def _salva_sessioni(app):
    now = time.time()
    app["sessioni"] = {k: v for k, v in app["sessioni"].items() if v["scade"] > now}
    tmp = _sessioni_path(app) + ".tmp"
    with open(tmp, "w") as f:
        json.dump(app["sessioni"], f)
    os.chmod(tmp, 0o600)
    os.replace(tmp, _sessioni_path(app))


def _utente(request):
    """Sessione valida solo se l'account esiste ancora, non è bloccato, è ancora amministratore e la password
    non è cambiata dall'accesso: chi perde i permessi esce subito, non dopo 12 ore."""
    tok = request.cookies.get(COOKIE, "")
    chiave = _h(tok) if tok else None
    s = request.app["sessioni"].get(chiave) if chiave else None
    if not s or s["scade"] <= time.time():
        return None
    try:
        a = request.app["registro"].trova(s["nome"])
    except Exception:
        log.exception("lettura degli account")
        return None
    if a is None or a.bloccato or not a.amministratore or a.impronta() != s.get("impronta"):
        request.app["sessioni"].pop(chiave, None)
        _salva_sessioni(request.app)
        return None
    s["livello"] = a.livello
    return s


@web.middleware
async def protezione(request, handler):
    p = request.path
    if p.startswith("/api/admin/"):
        u = _utente(request)
        if not u:
            return J({"ok": False, "errore": "accesso richiesto"}, status=401)
        if request.method == "POST" and request.content_type not in ("application/json",) and "/backup/scarica" not in p:
            return J({"ok": False, "errore": "richiesta non valida"}, status=400)   # contro CSRF da form esterni
        request["utente"] = u
    resp = await handler(request)
    resp.headers.setdefault("X-Content-Type-Options", "nosniff")
    resp.headers.setdefault("Referrer-Policy", "same-origin")
    resp.headers.setdefault("X-Frame-Options", "SAMEORIGIN")
    if p.startswith("/static/"):
        resp.headers.setdefault("Cache-Control", "no-cache")     # ricontrolla sempre: dopo un aggiornamento niente file vecchi
    elif p.startswith("/mappe/"):
        resp.headers.setdefault("Cache-Control", "public, max-age=604800")
    return resp


async def _json(request) -> dict:
    try:
        d = await request.json()
        return d if isinstance(d, dict) else {}
    except Exception:
        return {}


def _registra(request, azione, dettagli, esito):
    u = request.get("utente") or {}
    request.app["stat"].registra(u.get("nome"), _ip(request), azione, dettagli, esito)


# ------------------------------------------------------------------------------------------- pagine
@routes.get("/")
async def index(request):
    return web.FileResponse(os.path.join(request.app["cfg"].base, "static", "index.html"),
                            headers={"Cache-Control": "no-cache"})


@routes.get("/api/pubblico")
async def pubblico(request):
    """Stato essenziale, senza accesso: per la card della landing page."""
    app = request.app
    g = app["gioco"]
    out = {"nome": "Ultima Adventures", "stato": g.stato, "online": None,
           "indirizzo": app["cfg"]["indirizzo_pubblico"], "porta": app["cfg"]["porta_gioco"]}
    if g.stato == "acceso" and app.get("ultimo_stato"):
        out["online"] = app["ultimo_stato"].get("online")
        out["nome"] = app["ultimo_stato"].get("nome") or out["nome"]
    return J(out, headers={"Access-Control-Allow-Origin": "*"})


@routes.get("/api/sonda")
async def sonda(request):
    """Sonda per una pagina di stato: 200 se il gioco è acceso; altrimenti 503 con l'intestazione
    X-Balthasar-Interruttore (convenzione della landing di Balthasar: la card si mostra «in pausa»)."""
    g = request.app["gioco"]
    h = {"Cache-Control": "no-store"}
    if g.stato == "acceso":
        return web.Response(text="acceso\n", headers=h)
    h["X-Balthasar-Interruttore"] = "ultima-" + g.stato
    h["Retry-After"] = "3600"
    return web.Response(status=503, text=g.stato + "\n", headers=h)


@routes.get("/api/locale/stato")
async def stato_locale(request):
    """Stato per il bot di amministrazione sulla stessa macchina: solo da 127.0.0.1 e senza X-Forwarded-For
    (le richieste che passano da Apache lo hanno sempre). Niente password né indirizzi IP dei giocatori."""
    if request.remote not in ("127.0.0.1", "::1") or "X-Forwarded-For" in request.headers:
        raise web.HTTPForbidden()
    app = request.app
    g = app["gioco"]
    st = app.get("ultimo_stato") or {}
    out = {"ok": True, "stato": g.stato, "avviato_il": g.avviato_il, "ultimo_codice": g.ultimo_codice,
           "arresto_voluto": g.arresto_voluto, "riavvio_previsto": g.riavvio_previsto,
           "crash_totali": g.crash_totali, "ultimo_crash": g.ultimo_crash, "riavvio_sospeso": g.riavvio_sospeso,
           "pannello_avviato": app["avviato"], "online": st.get("online"), "account": st.get("account"),
           "pagine_aiuto": st.get("pagine_aiuto"), "ultimo_salvataggio": st.get("ultimo_salvataggio"),
           "salvataggi_automatici": st.get("salvataggi_automatici"), "nomi": None}
    conto = app.get("conto")
    out["conto_alla_rovescia"] = ({"azione": conto["azione"], "alle": conto["alle"]}
                                  if conto and not conto["task"].done() else None)
    backup = app["backup"].elenco()
    notturni = [b for b in backup if b["etichetta"] == "notturno"]
    out["bollettino"] = leggi_bollettino(app)
    out["serata"] = st.get("serata")
    out["ultimo_backup"] = backup[0] if backup else None

    out["ultimo_backup_notturno"] = notturni[0] if notturni else None
    if request.query.get("nomi") and g.stato == "acceso":
        gg = await app["api"].chiama("giocatori")
        if gg.get("ok"):
            out["nomi"] = [x.get("nome") for x in gg["giocatori"]]
    return J(out, headers={"Cache-Control": "no-store"})


@routes.get("/api/locale/cronaca")
async def cronaca_locale(request):
    """Le imprese dal gioco (boss, manufatti, missioni) per il canale Telegram: solo da 127.0.0.1, come
    /api/locale/stato. ?dopo=N restituisce gli eventi con numero maggiore di N; il numero riparte da 1 a
    ogni avvio del gioco ("avvio" cambia)."""
    if request.remote not in ("127.0.0.1", "::1") or "X-Forwarded-For" in request.headers:
        raise web.HTTPForbidden()
    g = request.app["gioco"]
    if g.stato != "acceso":
        return J({"ok": False, "errore": "gioco non acceso", "avvio": g.avviato_il})
    r = await request.app["api"].chiama("cronaca", params={"dopo": request.query.get("dopo", "0")})
    r["avvio"] = g.avviato_il
    return J(r, headers={"Cache-Control": "no-store"})


# ------------------------------------------------------------------------------------------- accesso


@routes.post("/api/login")
async def login(request):
    app = request.app
    ip = _ip(request)
    attesa = app["limitatore"].bloccato(ip)
    if attesa:
        return J({"ok": False, "errore": f"troppi tentativi: riprova tra {attesa // 60 + 1} minuti"}, status=429)
    d = await _json(request)
    acct = app["registro"].verifica(str(d.get("nome", "")), str(d.get("password", "")))
    if not acct:
        app["limitatore"].errore(ip)
        app["stat"].registra(str(d.get("nome", ""))[:40], ip, "accesso", {}, "rifiutato")
        await asyncio.sleep(1.0)
        return J({"ok": False, "errore": "nome o password non validi, oppure l'account non è amministratore"}, status=403)
    app["limitatore"].successo(ip)
    tok = secrets.token_urlsafe(32)
    app["sessioni"][_h(tok)] = {"nome": acct.nome, "livello": acct.livello, "scade": time.time() + DURATA_SESSIONE,
                                "impronta": acct.impronta()}
    _salva_sessioni(app)
    app["stat"].registra(acct.nome, ip, "accesso", {}, "ok")
    resp = J({"ok": True, "nome": acct.nome, "livello": acct.livello})
    sicuro = request.secure or request.headers.get("X-Forwarded-Proto") == "https"
    resp.set_cookie(COOKIE, tok, max_age=DURATA_SESSIONE, httponly=True, samesite="Strict", secure=sicuro)
    return resp


@routes.post("/api/logout")
async def logout(request):
    tok = request.cookies.get(COOKIE, "")
    request.app["sessioni"].pop(_h(tok), None)
    _salva_sessioni(request.app)
    resp = J({"ok": True})
    resp.del_cookie(COOKIE)
    return resp


@routes.get("/api/io")
async def io(request):
    u = _utente(request)
    return J({"ok": bool(u), "nome": u["nome"] if u else None, "livello": u["livello"] if u else None})


# ------------------------------------------------------------------------------------------- stato e controllo
@routes.get("/api/admin/stato")
async def stato(request):
    app = request.app
    g = app["gioco"]
    conto = app.get("conto")
    out = {"ok": True, "stato": g.stato, "avviato_il": g.avviato_il, "ultimo_codice": g.ultimo_codice,
           "risorse": g.risorse(), "gioco": None, "ultima_riga": g.n_riga, "arresto_voluto": g.arresto_voluto,
           "riavvio_previsto": g.riavvio_previsto,
           "conto_alla_rovescia": ({"azione": conto["azione"], "alle": conto["alle"]} if conto and not conto["task"].done() else None)}
    if g.stato in ("acceso", "avvio"):
        st = await app["api"].chiama("stato")
        if st.get("ok"):
            out["gioco"] = st
            app["ultimo_stato"] = st
            if g.stato == "avvio":
                g.stato = "acceso"
    return J(out)


def _minuti_avviso(d) -> int:
    try:
        v = int(d.get("avviso_min", 0) or 0)
    except (TypeError, ValueError):
        raise ValueError("minuti di avviso non validi")
    if not 0 <= v <= 60:
        raise ValueError("i minuti di avviso vanno da 0 a 60")
    return v


def _annulla_conto(app) -> bool:
    c = app.get("conto")
    app["conto"] = None
    if c and not c["task"].done():
        c["task"].cancel()
        return True
    return False


@routes.post("/api/admin/avvia")
async def avvia(request):
    g = request.app["gioco"]
    try:
        await g.avvia()
        _registra(request, "avvio server", {}, "ok")
        return J({"ok": True, "messaggio": "server in avvio: il primo avvio compila gli script (1-2 minuti)"})
    except Exception as e:
        return J({"ok": False, "errore": str(e)}, status=409)


async def _ferma_o_riavvia(request, riavvia: bool):
    app = request.app
    g = app["gioco"]
    try:
        avviso = _minuti_avviso(await _json(request))
    except ValueError as e:
        return J({"ok": False, "errore": str(e)}, status=400)
    if not g.acceso:
        if not riavvia:
            if g.riavvio_previsto:
                g.annulla_riavvio()
                _registra(request, "arresto server", {}, "ok (riavvio automatico annullato)")
                return J({"ok": True, "messaggio": "riavvio automatico annullato: il server resta spento"})
            return J({"ok": False, "errore": "il server è già spento"}, status=409)

        try:
            await g.avvia()
        except Exception as e:
            return J({"ok": False, "errore": str(e)}, status=409)
        _registra(request, "riavvio server", {"avviso_min": 0}, "ok (era spento)")
        return J({"ok": True, "messaggio": "server in avvio"})
    sostituito = _annulla_conto(app)
    azione = "riavvio" if riavvia else "arresto"
    _registra(request, azione + " server", {"avviso_min": avviso}, "ok")
    task = asyncio.create_task(_ferma_con_avviso(app, avviso, riavvia, g.avviato_il))
    app["conto"] = {"task": task, "azione": azione, "alle": time.time() + avviso * 60}
    msg = (f"{azione} in corso" if not avviso else
           f"{azione} tra {avviso} minuti (i giocatori sono stati avvisati)") + (": sostituisce il conto alla rovescia precedente" if sostituito else "")
    return J({"ok": True, "messaggio": msg})


@routes.post("/api/admin/ferma")
async def ferma(request):
    return await _ferma_o_riavvia(request, False)


@routes.post("/api/admin/riavvia")
async def riavvia(request):
    return await _ferma_o_riavvia(request, True)


@routes.post("/api/admin/annulla-arresto")
async def annulla_arresto(request):
    if not _annulla_conto(request.app):
        return J({"ok": False, "errore": "nessun conto alla rovescia in corso"}, status=409)
    g = request.app["gioco"]
    if g.acceso:
        await request.app["api"].chiama("azione", post={"tipo": "annuncio", "testo": "Lo spegnimento del server è stato annullato.", "colore": 0x3F})
    _registra(request, "annulla arresto", {}, "ok")
    return J({"ok": True, "messaggio": "conto alla rovescia annullato"})


async def _ferma_con_avviso(app, minuti: int, riavvia: bool, avvio_atteso):
    """Conto alla rovescia: si ferma se il server viene spento o riavviato nel frattempo (avvio diverso)."""
    g, api = app["gioco"], app["api"]
    parola = "riavvio" if riavvia else "spegnimento"
    stesso = lambda: g.acceso and g.avviato_il == avvio_atteso
    try:
        for resto in range(minuti, 0, -1):
            if not stesso():
                return
            await api.chiama("azione", post={"tipo": "annuncio", "testo": f"{parola.capitalize()} del server tra {resto} minut{'o' if resto == 1 else 'i'}. Mettetevi al sicuro!", "colore": 0x22})
            await asyncio.sleep(60)
        if not stesso():
            return
        await api.chiama("azione", post={"tipo": "annuncio", "testo": f"{parola.capitalize()} del server in corso: il mondo viene salvato.", "colore": 0x22})
        await asyncio.sleep(2)
        if not stesso():
            return
        if app.get("conto") and app["conto"]["task"] is asyncio.current_task():
            app["conto"] = None          # da qui in poi non si annulla più: l'arresto non va interrotto a metà
        if riavvia:
            await g.riavvia()
        else:
            await g.ferma()
    except asyncio.CancelledError:
        raise
    except Exception as e:
        g.riga("pannello", f"{parola} non riuscito: {e}")


@routes.post("/api/admin/console")
async def console_cmd(request):
    d = await _json(request)
    cmd = str(d.get("comando", ""))
    if not cmd.strip():
        return J({"ok": False, "errore": "comando vuoto"}, status=400)
    motivo = comando_vietato(cmd)
    if motivo:
        return J({"ok": False, "errore": motivo}, status=400)
    try:
        await request.app["gioco"].comando(cmd.strip())
        _registra(request, "console", {"comando": cmd.strip()}, "ok")
        return J({"ok": True})
    except Exception as e:
        return J({"ok": False, "errore": str(e)}, status=409)



@routes.get("/api/admin/console")
async def console_log(request):
    g = request.app["gioco"]
    dopo = int(request.query.get("dopo", 0) or 0)
    righe = [r for r in g.righe if r["n"] > dopo]
    return J({"ok": True, "righe": righe[-1500:], "ultima": g.n_riga})


# ------------------------------------------------------------------------------------------- dati e azioni di gioco
LETTURE = {"giocatori", "personaggio", "account", "mondo", "luoghi", "oggetti-mappa", "pagine", "impostazioni", "prigione", "contenuto"}


@routes.get("/api/admin/gioco/{percorso}")
async def gioco_get(request):
    p = request.match_info["percorso"]
    if p not in LETTURE:
        raise web.HTTPNotFound()
    return J(await request.app["api"].chiama(p, params=dict(request.query)))


AZIONI_SU_ACCOUNT = {"livello", "password", "elimina-account", "blocca", "sblocca"}
TIPI_INTERNI = {"salva"}       # "salva" passa dai pulsanti dei backup


def _controlla_grado(request, d: dict) -> str | None:
    """Un amministratore non può agire su account di grado pari o superiore al suo (tranne la propria password),
    né assegnare un grado superiore al proprio. Lo stesso controllo lo fa anche il gioco."""
    tipo = str(d.get("tipo", ""))
    if tipo not in AZIONI_SU_ACCOUNT:
        return None
    reg = request.app["registro"]
    io_ = reg.trova(request["utente"]["nome"])
    altro = reg.trova(str(d.get("account", "")))
    if io_ is None:
        return "permessi insufficienti"
    if altro is None:
        return None                     # risponde il gioco ("account non trovato")
    mio, suo = io_.grado, altro.grado
    stesso = altro.nome.lower() == io_.nome.lower()
    if tipo == "password" and stesso:
        return None
    if stesso:
        return "non puoi farlo sul tuo account"
    if suo >= mio and io_.livello != "Owner":
        return f"l'account {altro.nome} ha un grado pari o superiore al tuo"
    if tipo == "livello":
        nuovo = str(d.get("livello", ""))
        if nuovo not in auth.LIVELLI:
            return "livello non valido"
        if auth.LIVELLI.index(nuovo) > mio:
            return "non puoi assegnare un grado superiore al tuo"
    return None


@routes.post("/api/admin/azione")
async def azione(request):
    d = await _json(request)
    tipo = str(d.get("tipo", ""))
    errore = _controlla_grado(request, d)
    if errore:
        _registra(request, tipo, {k: v for k, v in d.items() if k not in ("nuova", "tipo")}, "rifiutato: " + errore)
        return J({"ok": False, "errore": errore}, status=403)
    dati = {k: v for k, v in d.items() if v is not None}
    dati["autore"] = request["utente"]["nome"]
    r = await request.app["api"].chiama("azione", post=dati)
    dettagli = {k: v for k, v in dati.items() if k not in ("nuova", "autore", "tipo")}       # mai registrare password
    _registra(request, tipo, dettagli, "ok" if r.get("ok") else ("errore: " + str(r.get("errore"))))
    return J(r, status=200 if r.get("ok") else 400)


@routes.get("/api/admin/storico")
async def storico(request):
    q = request.query
    try:
        serial = int(q["serial"]) if q.get("serial") else None
    except ValueError:
        return J({"ok": False, "errore": "serial non valido"}, status=400)
    return J({"ok": True, "voci": request.app["stat"].storico(q.get("account") or None, serial)})


@routes.post("/api/admin/nota")
async def nota(request):
    """Nota di moderazione su un account (ed eventualmente un suo personaggio): resta nello storico."""
    d = await _json(request)
    testo = str(d.get("testo", "")).strip()[:2000]
    account = str(d.get("account", "")).strip()
    if not testo or not account:
        return J({"ok": False, "errore": "servono l'account e il testo della nota"}, status=400)
    if request.app["registro"].trova(account) is None:
        return J({"ok": False, "errore": "account non trovato"}, status=404)
    dettagli = {"account": account, "testo": testo}
    try:
        if d.get("serial"):
            dettagli["serial"] = int(d["serial"])
    except ValueError:
        pass
    _registra(request, "nota", dettagli, "ok")
    return J({"ok": True, "messaggio": "nota aggiunta allo storico"})


def _ip_per_account(app) -> dict[str, list[str]]:
    out: dict[str, list[str]] = {}
    for a in app["registro"].tutti():
        for ip in a.ips:
            out.setdefault(ip, []).append(a.nome)
    return out


@routes.get("/api/admin/ip")
async def ip_account(request):
    """Indirizzi usati da un account e gli altri account che li hanno usati; senza account: gli indirizzi
    condivisi da più account. Dai salvataggi (accounts.xml), quindi anche a server spento."""
    app = request.app
    per_ip = _ip_per_account(app)
    nome = request.query.get("account")
    if nome:
        a = app["registro"].trova(nome)
        if a is None:
            return J({"ok": False, "errore": "account non trovato"}, status=404)
        return J({"ok": True, "account": a.nome,
                  "indirizzi": [{"ip": ip, "altri": sorted(x for x in per_ip.get(ip, []) if x != a.nome)} for ip in a.ips]})
    condivisi = [{"ip": ip, "account": sorted(l)} for ip, l in per_ip.items() if len(l) > 1]
    condivisi.sort(key=lambda x: -len(x["account"]))
    return J({"ok": True, "condivisi": condivisi})


@routes.get("/api/admin/account-offline")

async def account_offline(request):
    out = []
    for a in request.app["registro"].tutti():
        out.append({"nome": a.nome, "livello": a.livello, "bloccato": a.bloccato, "creato": a.creato,
                    "ultimo_accesso": a.ultimo, "n_personaggi": a.personaggi})
    return J({"ok": True, "account": out})


# ------------------------------------------------------------------------------------------- statistiche e registro
PERIODI = {"6h": 6 * 3600, "24h": 86400, "7g": 7 * 86400, "30g": 30 * 86400, "1a": 365 * 86400}


@routes.get("/api/admin/statistiche")
async def statistiche(request):
    sec = PERIODI.get(request.query.get("periodo", "24h"), 86400)
    st = request.app["stat"]
    return J({"ok": True, "serie": st.serie(sec), "riepilogo": st.riepilogo()})


@routes.get("/api/admin/registro")
async def registro(request):
    return J({"ok": True, "voci": request.app["stat"].registro(300)})


@routes.get("/api/admin/sistema")
async def sistema(request):
    cfg = request.app["cfg"]
    du = shutil.disk_usage(cfg["server_dir"])
    out = {"ok": True, "host": platform.node(), "sistema": platform.platform(), "python": platform.python_version(),
           "pannello_avviato": request.app["avviato"], "disco_libero_gb": round(du.free / 1e9, 1),
           "disco_totale_gb": round(du.total / 1e9, 1)}
    if psutil:
        vm = psutil.virtual_memory()
        out.update({"cpu_host": psutil.cpu_percent(None), "ram_host_mb": round(vm.used / 1048576),
                    "ram_host_tot_mb": round(vm.total / 1048576), "carico": os.getloadavg(),
                    "avvio_host": int(psutil.boot_time())})
    saves = os.path.join(cfg["server_dir"], "Saves")
    try:
        out["salvataggi_mb"] = round(sum(os.path.getsize(os.path.join(dp, f)) for dp, _, fs in os.walk(saves) for f in fs) / 1048576, 1)
    except OSError:
        pass
    return J(out)


# ------------------------------------------------------------------------------------------- impostazioni
def _cfg_path(app):
    return os.path.join(app["cfg"]["server_dir"], "Data", "pannello-impostazioni.cfg")


def _leggi_cfg(app) -> dict:
    out = {}
    try:
        with open(_cfg_path(app), encoding="utf-8") as f:
            for r in f:
                r = r.strip()
                if r and not r.startswith("#") and "=" in r:
                    k, v = r.split("=", 1)
                    out[k.strip()] = v.strip()
    except OSError:
        pass
    return out


@routes.get("/api/admin/impostazioni")
async def impostazioni_get(request):
    app = request.app
    return J({"ok": True, "catalogo": app["catalogo"], "valori": _leggi_cfg(app)})


def _controlla_limiti(c: dict, v: float) -> str | None:
    if math.isnan(v) or math.isinf(v):
        return f"valore non valido per {c['nome']}"
    if "valori" in c and v not in c["valori"]:
        return f"{c['nome']}: valori ammessi " + ", ".join(str(x) for x in c["valori"])
    if "min" in c and v < c["min"]:
        return f"{c['nome']}: il minimo è {c['min']}"
    if "max" in c and v > c["max"]:
        return f"{c['nome']}: il massimo è {c['max']}"
    return None


@routes.post("/api/admin/impostazioni")
async def impostazioni_post(request):
    app = request.app
    d = await _json(request)
    nuovi = d.get("valori") or {}
    if not isinstance(nuovi, dict):
        return J({"ok": False, "errore": "richiesta non valida"}, status=400)
    tipi = {c["nome"]: c["tipo"] for c in app["catalogo"]}
    meta = {c["nome"]: c for c in app["catalogo"]}
    attuali = _leggi_cfg(app)
    cambiati = {}
    for k, v in nuovi.items():
        if k not in tipi:
            return J({"ok": False, "errore": f"impostazione sconosciuta: {k}"}, status=400)
        if v is None or v == "":
            if k in attuali:
                cambiati[k] = None
                attuali.pop(k)
            continue
        t = tipi[k]
        try:
            if t == "int":
                n = float(str(v).replace(",", "."))
                if not n.is_integer():
                    raise ValueError
                errore = _controlla_limiti(meta[k], n)
                v = str(int(n))
            elif t == "double":
                n = float(str(v).replace(",", "."))
                errore = _controlla_limiti(meta[k], n)
                v = repr(n)
            elif t == "bool":
                v = "true" if str(v).lower() in ("true", "1", "si", "sì", "on") else "false"
            else:
                v = "".join(ch for ch in str(v) if ch.isprintable()).strip()
        except (ValueError, OverflowError):
            return J({"ok": False, "errore": f"valore non valido per {k}"}, status=400)
        if t in ("int", "double") and errore:
            return J({"ok": False, "errore": errore}, status=400)
        if attuali.get(k) != v:
            cambiati[k] = v
            attuali[k] = v
    riavvio = sorted(k for k in cambiati if meta[k].get("riavvio"))
    with open(_cfg_path(app) + ".tmp", "w", encoding="utf-8") as f:
        f.write("# Impostazioni scritte dal pannello di amministrazione (chiave=valore). Le chiavi assenti usano il valore del codice.\n")
        for k in sorted(attuali):
            f.write(f"{k}={attuali[k]}\n")
    os.replace(_cfg_path(app) + ".tmp", _cfg_path(app))
    if app["gioco"].acceso:
        await app["api"].chiama("ricarica-impostazioni")
    _registra(request, "impostazioni", cambiati, "ok")
    return J({"ok": True, "cambiati": cambiati, "riavvio": riavvio})


# ------------------------------------------------------------------------------------------- bollettino
def _bollettino_path(app):
    return os.path.join(app["cfg"].data_dir, "bollettino.json")


def leggi_bollettino(app) -> dict | None:
    try:
        with open(_bollettino_path(app), encoding="utf-8") as f:
            return json.load(f)
    except (OSError, ValueError):
        return None


def scrivi_bollettino(app, autore: str = "automatico") -> dict:
    """Bollettino settimanale dell'Equilibrio: Info/Bollettino.txt (in cima al messaggio del giorno del gioco)
    e data/bollettino.json (lo legge anche il bot Telegram per il canale)."""
    st = app.get("ultimo_stato") or {}
    s = app["stat"].settimana()
    motd, semplice = testo_bollettino(s, st.get("campione_bene"), st.get("campione_male"))
    p = os.path.join(app["cfg"]["server_dir"], "Info", "Bollettino.txt")
    with open(p + ".tmp", "w", encoding="utf-8", newline="\r\n") as f:
        f.write(motd)
    os.replace(p + ".tmp", p)
    b = {"ts": int(time.time()), "testo": semplice, "autore": autore, "settimana": s}
    tmp = _bollettino_path(app) + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(b, f, ensure_ascii=False)
    os.replace(tmp, _bollettino_path(app))
    return b


def bollettino_dovuto(app, ora: dt.datetime | None = None) -> bool:
    """Il lunedì dalle 06:00 (ora locale), se l'ultimo bollettino ha più di 6 giorni."""
    ora = ora or dt.datetime.now()
    if ora.weekday() != 0 or ora.hour < 6:
        return False
    b = leggi_bollettino(app)
    return not b or time.time() - b.get("ts", 0) > 6 * 86400


@routes.get("/api/admin/bollettino")
async def bollettino_get(request):
    app = request.app
    st = app.get("ultimo_stato") or {}
    s = app["stat"].settimana()
    _, anteprima = testo_bollettino(s, st.get("campione_bene"), st.get("campione_male"))
    return J({"ok": True, "ultimo": leggi_bollettino(app), "anteprima": anteprima})


@routes.post("/api/admin/bollettino")
async def bollettino_post(request):
    try:
        b = scrivi_bollettino(request.app, request["utente"]["nome"])
    except OSError as e:
        return J({"ok": False, "errore": str(e)}, status=500)
    _registra(request, "bollettino", {}, "ok")
    return J({"ok": True, "bollettino": b, "messaggio": "bollettino pubblicato nel messaggio del giorno"})


# ------------------------------------------------------------------------------------------- testi

def _testi(app) -> dict:
    sd = app["cfg"]["server_dir"]
    return {"news": os.path.join(sd, "Info", "News.txt"), "regole": os.path.join(sd, "Info", "Rules.txt"),
            "guida": os.path.join(sd, "Data", "Guida")}


@routes.get("/api/admin/testi")
async def testi_get(request):
    t = _testi(request.app)
    def leggi(p):
        try:
            with open(p, encoding="utf-8", errors="replace") as f:
                return f.read().replace("\r\n", "\n")
        except OSError:
            return ""
    guida = []
    if os.path.isdir(t["guida"]):
        for n in sorted(os.listdir(t["guida"])):
            if n.endswith(".txt"):
                guida.append({"file": n, "testo": leggi(os.path.join(t["guida"], n))})
    return J({"ok": True, "news": leggi(t["news"]), "regole": leggi(t["regole"]), "guida": guida})


@routes.post("/api/admin/testi")
async def testi_post(request):
    t = _testi(request.app)
    d = await _json(request)
    scritti = []
    def scrivi(p, testo):
        with open(p + ".tmp", "w", encoding="utf-8", newline="\r\n") as f:
            f.write(str(testo).replace("\r\n", "\n"))
        os.replace(p + ".tmp", p)
    for chiave in ("news", "regole"):
        if chiave in d:
            scrivi(t[chiave], d[chiave]); scritti.append(chiave)
    for g in d.get("guida") or []:
        nome = os.path.basename(str(g.get("file", "")))
        if not nome.endswith(".txt"):
            continue
        os.makedirs(t["guida"], exist_ok=True)
        scrivi(os.path.join(t["guida"], nome), g.get("testo", "")); scritti.append("guida/" + nome)
    _registra(request, "testi", {"file": scritti}, "ok")
    return J({"ok": True, "scritti": scritti, "nota": "il messaggio del giorno si aggiorna subito; la guida in gioco con [guida ricarica o al riavvio"})


# ------------------------------------------------------------------------------------------- backup
@routes.get("/api/admin/backup")
async def backup_elenco(request):
    return J({"ok": True, "backup": request.app["backup"].elenco(), "cartella": request.app["cfg"]["backup_dir"]})


@routes.post("/api/admin/backup")
async def backup_crea(request):
    app = request.app
    try:
        nome = await backup_coerente(app["gioco"], app["api"], app["backup"], "pannello")
    except Exception as e:
        _registra(request, "backup", {}, "errore: " + str(e))
        return J({"ok": False, "errore": str(e)}, status=409)
    _registra(request, "backup", {"nome": nome}, "ok")
    return J({"ok": True, "nome": nome})


@routes.post("/api/admin/backup/ripristina")
async def backup_ripristina(request):
    app = request.app
    g = app["gioco"]
    d = await _json(request)
    async with g.lock:             # nessun avvio (nemmeno automatico) durante il ripristino
        if g.acceso or g.stato != "spento":
            return J({"ok": False, "errore": "spegni il server prima di ripristinare un backup"}, status=409)
        g.annulla_riavvio()
        try:
            loop = asyncio.get_running_loop()
            parcheggio = await loop.run_in_executor(None, app["backup"].ripristina, str(d.get("nome", "")))
        except Exception as e:
            return J({"ok": False, "errore": str(e)}, status=400)
    _registra(request, "ripristino backup", {"nome": d.get("nome"), "salvataggi_precedenti": parcheggio}, "ok")
    return J({"ok": True, "messaggio": f"backup ripristinato; i salvataggi precedenti sono in {parcheggio}"})


@routes.get("/api/admin/backup/scarica/{nome}")
async def backup_scarica(request):
    try:
        p = request.app["backup"].percorso(request.match_info["nome"])
    except FileNotFoundError:
        raise web.HTTPNotFound()
    return web.FileResponse(p, headers={"Content-Disposition": f'attachment; filename="{os.path.basename(p)}"'})


# ------------------------------------------------------------------------------------------- segnaposti sulla mappa
TIPI_SEGNAPOSTO = {"interesse", "evento", "pericolo", "tesoro", "dungeon", "citta", "portale", "missione", "problema", "nota"}


def _segnaposti_path(app):
    return os.path.join(app["cfg"].data_dir, "segnaposti.json")


def _leggi_segnaposti(app) -> list:
    try:
        with open(_segnaposti_path(app), encoding="utf-8") as f:
            return json.load(f)
    except (OSError, ValueError):
        return []


def _scrivi_segnaposti(app, lista):
    tmp = _segnaposti_path(app) + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(lista, f, ensure_ascii=False, indent=1)
    os.replace(tmp, _segnaposti_path(app))


def _campi_segnaposto(d: dict, base: dict) -> dict:
    out = dict(base)
    for k in ("mappa", "x", "y", "raggio"):
        if k in d:
            out[k] = int(float(d[k]))
    for k, lim in (("titolo", 80), ("nota", 2000)):
        if k in d:
            out[k] = str(d[k]).strip()[:lim]
    if "tipo" in d:
        out["tipo"] = str(d["tipo"])
    if out.get("tipo") not in TIPI_SEGNAPOSTO:
        raise ValueError("tipo di segnaposto sconosciuto")
    if not out.get("titolo"):
        raise ValueError("il titolo è obbligatorio")
    out["raggio"] = max(0, min(2000, out.get("raggio", 0)))
    return out


@routes.get("/api/admin/segnaposti")
async def segnaposti_elenco(request):
    return J({"ok": True, "segnaposti": _leggi_segnaposti(request.app)})


@routes.post("/api/admin/segnaposti")
async def segnaposti_crea(request):
    app = request.app
    d = await _json(request)
    try:
        s = _campi_segnaposto(d, {"id": secrets.token_hex(6), "autore": request["utente"]["nome"], "creato": int(time.time()),
                                  "titolo": "", "nota": "", "raggio": 0})
        if "mappa" not in s or "x" not in s or "y" not in s:
            raise ValueError("posizione mancante")
    except (ValueError, TypeError) as e:
        return J({"ok": False, "errore": str(e)}, status=400)
    lista = _leggi_segnaposti(app)
    lista.append(s)
    _scrivi_segnaposti(app, lista)
    _registra(request, "segnaposto creato", {"titolo": s["titolo"], "mappa": s["mappa"], "x": s["x"], "y": s["y"]}, "ok")
    return J({"ok": True, "segnaposto": s})


@routes.post("/api/admin/segnaposti/{id}")
async def segnaposti_modifica(request):
    app = request.app
    d = await _json(request)
    lista = _leggi_segnaposti(app)
    i = next((n for n, s in enumerate(lista) if s["id"] == request.match_info["id"]), None)
    if i is None:
        return J({"ok": False, "errore": "segnaposto non trovato"}, status=404)
    if d.get("elimina"):
        s = lista.pop(i)
        _scrivi_segnaposti(app, lista)
        _registra(request, "segnaposto eliminato", {"titolo": s["titolo"]}, "ok")
        return J({"ok": True})
    try:
        s = _campi_segnaposto(d, lista[i])
    except (ValueError, TypeError) as e:
        return J({"ok": False, "errore": str(e)}, status=400)
    s["modificato"], s["modificato_da"] = int(time.time()), request["utente"]["nome"]
    lista[i] = s
    _scrivi_segnaposti(app, lista)
    _registra(request, "segnaposto modificato", {"titolo": s["titolo"]}, "ok")
    return J({"ok": True, "segnaposto": s})


# ------------------------------------------------------------------------------------------- ciclo di fondo
async def campionatore(app):
    g, api, st = app["gioco"], app["api"], app["stat"]
    while True:
        try:
            if g.acceso and g.stato == "acceso":
                s = await api.chiama("stato")
                if s.get("ok"):
                    app["ultimo_stato"] = s
                    st.campione(s, g.risorse())
                    gg = await api.chiama("giocatori")
                    if gg.get("ok") and g.acceso:
                        st.aggiorna_sessioni(gg["giocatori"])
            elif not g.acceso:
                app["ultimo_stato"] = None
            if bollettino_dovuto(app):
                scrivi_bollettino(app)
                log.info("bollettino settimanale dell'Equilibrio scritto")
        except Exception:
            log.exception("campionatore")
        await asyncio.sleep(app["cfg"]["campionamento_s"] if g.acceso else 5)


async def all_avvio(app):
    app["avviato"] = int(time.time())
    app["fifo_task"] = asyncio.create_task(app["gioco"].ascolta_fifo())
    app["camp_task"] = asyncio.create_task(campionatore(app))
    # avvio_automatico (predefinito): il gioco parte con il pannello, quindi anche al boot (server 24 ore su 24).
    # Senza, riprende il server solo se il pannello era stato riavviato con il gioco acceso (non dopo un riavvio
    # della macchina): il gioco si accende a richiesta.
    flag = os.path.join(app["cfg"].data_dir, "riprendi")
    riprendi = False
    if os.path.exists(flag):
        try:
            ts = float(open(flag).read().strip() or 0)
        except ValueError:
            ts = 0
        os.remove(flag)
        boot = psutil.boot_time() if psutil else 0
        riprendi = ts > boot
    if app["cfg"].get("avvio_automatico", True) or riprendi:
        log.info("avvio del server di gioco insieme al pannello" if not riprendi else
                 "riprendo il server di gioco acceso prima del riavvio del pannello")
        try:
            await app["gioco"].avvia()
        except Exception as e:
            log.error("avvio del server di gioco non riuscito: %s", e)


async def alla_chiusura(app):
    g = app["gioco"]
    _annulla_conto(app)
    g.annulla_riavvio()
    if g.acceso:
        with open(os.path.join(app["cfg"].data_dir, "riprendi"), "w") as f:
            f.write(str(time.time()))
        await g.ferma()
    app["stat"].chiudi_tutto()
    for k in ("fifo_task", "camp_task"):
        if app.get(k):
            app[k].cancel()
    try:    # sblocca il thread fermo in lettura sulla FIFO, altrimenti la chiusura resta in attesa
        fd = os.open(app["cfg"]["fifo"], os.O_WRONLY | os.O_NONBLOCK)
        os.close(fd)
    except OSError:
        pass
    if app["api"].sessione:
        await app["api"].sessione.close()


def crea_app(config_path: str) -> web.Application:
    cfg = Config(config_path)
    app = web.Application(middlewares=[protezione], client_max_size=4 * 1024 * 1024)
    app["cfg"] = cfg
    app["gioco"] = Gioco(cfg)
    app["api"] = ApiGioco(cfg, app["gioco"])
    app["stat"] = Statistiche(cfg)
    app["gioco"].api = app["api"]
    app["gioco"].su_avvio = app["stat"].avvio
    app["gioco"].su_fine = app["stat"].fine_avvio
    app["conto"] = None

    app["backup"] = Backup(cfg)
    app["registro"] = auth.Registro(cfg["server_dir"])
    app["limitatore"] = auth.Limitatore()
    app["ultimo_stato"] = None
    try:
        with open(_sessioni_path(app)) as f:
            app["sessioni"] = json.load(f)
    except (OSError, ValueError):
        app["sessioni"] = {}
    with open(os.path.join(cfg.base, "impostazioni-meta.json"), encoding="utf-8") as f:
        app["catalogo"] = json.load(f)
    app.add_routes(routes)
    app.router.add_static("/static/", os.path.join(cfg.base, "static"))
    if os.path.isdir(cfg.mappe_dir):
        app.router.add_static("/mappe/", cfg.mappe_dir)
    app.on_startup.append(all_avvio)
    app.on_shutdown.append(alla_chiusura)
    return app
