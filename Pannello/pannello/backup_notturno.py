"""Backup notturno coerente dei salvataggi (lanciato da ultima-backup.timer come utente ultima).
Se il gioco è acceso sospende i salvataggi automatici tramite l'API interna, salva il mondo, archivia e li
riattiva; se è spento archivia e basta. Rotazione: backup_notturni_da_tenere (predefinito 14).
Uso: python3 -m pannello.backup_notturno --config /opt/ultima-adventures/pannello/config.json"""
from __future__ import annotations

import argparse
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request

from .core import Backup, Config


def _api(cfg: Config, token: str, percorso: str, dati: dict) -> dict | None:
    req = urllib.request.Request(f"http://127.0.0.1:{cfg['api_porta']}/{percorso}",
                                 data=urllib.parse.urlencode(dati).encode(), headers={"X-Token": token})
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            return json.loads(r.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        try:
            return json.loads(e.read().decode("utf-8"))
        except ValueError:
            return {"ok": False, "errore": f"HTTP {e.code}"}
    except (OSError, ValueError):
        return None                         # gioco spento (o API non attiva)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--config", required=True)
    ap.add_argument("--etichetta", default="notturno")
    a = ap.parse_args()
    cfg = Config(a.config)
    try:
        with open(os.path.join(cfg["server_dir"], "Data", "pannello-token.txt")) as f:
            token = f.read().strip()
    except OSError:
        token = ""
    sospesi = False
    if token:
        r = _api(cfg, token, "salvataggi-automatici", {"attivi": "0", "minuti": "20"})
        sospesi = bool(r and r.get("ok"))
        if sospesi:
            r = _api(cfg, token, "azione", {"tipo": "salva"})
            if not (r and r.get("ok")):
                _api(cfg, token, "salvataggi-automatici", {"attivi": "1"})
                print(f"salvataggio del mondo non riuscito: {r and r.get('errore')}", file=sys.stderr)
                return 1
            print("gioco acceso: salvataggi automatici sospesi e mondo salvato")
        elif r is not None:
            print(f"API del gioco: {r.get('errore')}", file=sys.stderr)
    try:
        nome = Backup(cfg).crea(a.etichetta)
    finally:
        if sospesi:
            _api(cfg, token, "salvataggi-automatici", {"attivi": "1"})
    print(f"backup creato: {nome}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
