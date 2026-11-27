#!/usr/bin/env python3
"""Prepara il manuale per il web: Documentazione/Manuale.html con il pulsante di download del PDF
e i metadati della pagina, più il PDF con un nome senza spazi.
Uso: prepara-manuale.py <uscita> ["testo del link alla home"]"""
import os
import shutil
import sys

QUI = os.path.dirname(os.path.abspath(__file__))
DOC = os.path.join(QUI, "..", "..", "Documentazione")
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(QUI, "web")
PDF = "Manuale-Ultima-Adventures.pdf"
HOME = sys.argv[2] if len(sys.argv) > 2 else "Torna al sito"

os.makedirs(OUT, exist_ok=True)
html = open(os.path.join(DOC, "Manuale.html"), encoding="utf-8").read()
mb = os.path.getsize(os.path.join(DOC, "Manuale.pdf")) / 1048576

testa = '<title>Manuale di Ultima Adventures</title>'
assert testa in html
html = html.replace(testa, testa + '\n<meta name="description" content="Il manuale del giocatore di Ultima Adventures, '
                    'edizione italiana: primi passi, comandi, abilità, mestieri, magia, equipaggiamento e il mondo di Sosaria.">'
                    '\n<meta property="og:title" content="Manuale di Ultima Adventures">'
                    '\n<meta property="og:description" content="Guida completa per principianti ed esperti, da leggere online o scaricare in PDF.">', 1)

stile = '</style>'
assert stile in html
html = html.replace(stile, '.scarica{display:block;margin:0 0 12px;padding:8px 10px;border-radius:6px;background:var(--accent);'
                    'color:#fff!important;text-align:center;font:600 14px system-ui,sans-serif;text-decoration:none}'
                    '.scarica:hover{filter:brightness(1.1)}.scarica small{display:block;font-weight:400;opacity:.85;font-size:12px}'
                    '.ritorno{display:block;margin:0 0 10px;font:13px system-ui,sans-serif}@media print{.scarica,.ritorno{display:none}}\n' + stile, 1)

nav = '<nav><h2>Manuale di Ultima Adventures</h2>'
assert nav in html
html = html.replace(nav, nav + f'<a class="scarica" href="{PDF}" download>⬇ Scarica il PDF'
                    f'<small>231 pagine A4, {mb:.1f} MB, da stampare</small></a>'
                    f'<a class="ritorno" href="/">← {HOME}</a>', 1)

open(os.path.join(OUT, "index.html"), "w", encoding="utf-8").write(html)
shutil.copyfile(os.path.join(DOC, "Manuale.pdf"), os.path.join(OUT, PDF))
print("pronto in", OUT)
