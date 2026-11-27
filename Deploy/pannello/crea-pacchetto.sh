#!/bin/bash
# Crea il pacchetto di installazione del pannello dal repository.
# Uso:  ./crea-pacchetto.sh  <cartella-tasselli>  [cartella-uscita]
#   I tasselli della mappa si generano una volta sola dai file .mul del client/server:
#     python3 Pannello/strumenti/genera_mappe.py Server/Files /percorso/tasselli
# L'uscita contiene pannello.tar.gz e gli script: si copia sul server e si lancia installa-pannello.sh.
set -euo pipefail
QUI="$(dirname "$(readlink -f "$0")")"
REPO="$(readlink -f "$QUI/../..")"
TASSELLI="$(readlink -m "${1:?indica la cartella dei tasselli (con mappe.json)}")"
OUT="$(readlink -m "${2:-$REPO/../pacchetto-pannello}")"
[ -f "$TASSELLI/mappe.json" ] || { echo "In $TASSELLI manca mappe.json: genera prima i tasselli."; exit 1; }

ST=$(mktemp -d); trap 'rm -rf "$ST"' EXIT
mkdir -p "$ST/Pannello" "$ST/script"
cp -a "$REPO/Pannello/pannello" "$REPO/Pannello/static" "$REPO/Pannello/strumenti" "$REPO/Pannello/impostazioni-meta.json" "$ST/Pannello/"
find "$ST" -name __pycache__ -prune -exec rm -r {} +
cp -a "$TASSELLI" "$ST/mappe"
cd "$REPO/Server"
for f in "Scripts/MyServerSettings.cs" "Scripts/Server Functions/Accounting/AccountHandler.cs" \
         "Scripts/Server Functions/Pannello/PannelloApi.cs" "Scripts/Server Functions/Pannello/PannelloConfig.cs" \
         "Scripts/Server Functions/Pannello/PannelloPrigione.cs"; do
  mkdir -p "$ST/script/$(dirname "$f")"; cp -a "$f" "$ST/script/$f"
done
mkdir -p "$OUT"
tar -czf "$OUT/pannello.tar.gz" -C "$ST" Pannello mappe script
cp "$QUI/installa-pannello.sh" "$QUI/console-server.sh" "$QUI/config.esempio.json" \
   "$QUI/ultima-pannello.service" "$QUI/ultima-pannello.conf" "$OUT/"
chmod +x "$OUT"/*.sh
echo "Pacchetto pronto in $OUT ($(du -h "$OUT/pannello.tar.gz" | cut -f1))."
echo "Sul server:  sudo ./installa-pannello.sh pannello.tar.gz nome.pubblico.del.server"
