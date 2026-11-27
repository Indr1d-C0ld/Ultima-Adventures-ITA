import argparse
import logging
import os

from aiohttp import web

from .app import crea_app


def main():
    ap = argparse.ArgumentParser(description="Pannello di amministrazione di Ultima Adventures")
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    ap.add_argument("--config", default=os.path.join(base, "config.json"))
    ap.add_argument("--host")
    ap.add_argument("--port", type=int)
    ap.add_argument("--debug", action="store_true")
    a = ap.parse_args()
    logging.basicConfig(level=logging.DEBUG if a.debug else logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")
    app = crea_app(a.config)
    cfg = app["cfg"]
    web.run_app(app, host=a.host or cfg["http_host"], port=a.port or cfg["http_port"], access_log=None,
                shutdown_timeout=30, print=lambda *x: logging.getLogger("pannello").info("pannello in ascolto su %s:%s", a.host or cfg["http_host"], a.port or cfg["http_port"]))


if __name__ == "__main__":
    main()
