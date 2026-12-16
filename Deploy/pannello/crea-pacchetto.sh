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
# tutti gli script del gioco (il server li ricompila all'avvio): così il server resta uguale al repository
cd "$REPO/Server"
find Scripts -type f -name '*.cs' -print0 | tar -cf - --null -T - | tar -xf - -C "$ST/script"
# file di dati del gioco aggiornati dal repository (non modificabili dal pannello)
mkdir -p "$ST/dati"
for f in "Data/Localization/it/convo-keys.txt"; do
  mkdir -p "$ST/dati/$(dirname "$f")"; cp -a "$f" "$ST/dati/$f"
done
# la guida in gioco si modifica anche dal pannello: l'installatore la aggiorna solo se il file sul server è
# una versione già pubblicata nel repository (elenco delle impronte di tutte le versioni passate)
mkdir -p "$ST/dati/Data/Guida"
: > "$ST/dati/guida-versioni.md5"
for f in Data/Guida/*.txt; do
  cp -a "$f" "$ST/dati/$f"
  git -C "$REPO" log --format=%H -- "Server/$f" | while read -r c; do
    git -C "$REPO" show "$c:Server/$f" 2>/dev/null | md5sum | sed "s|-\$|$f|" >> "$ST/dati/guida-versioni.md5"
  done
done

mkdir -p "$OUT"
tar -czf "$OUT/pannello.tar.gz" -C "$ST" Pannello mappe script dati

cp "$QUI/installa-pannello.sh" "$QUI/console-server.sh" "$QUI/config.esempio.json" \
   "$QUI/ultima-pannello.service" "$QUI/ultima-pannello.conf" \
   "$REPO/Deploy/server-debian/backup-salvataggi.sh" "$REPO/Deploy/server-debian/ultima-backup.service" "$OUT/"

chmod +x "$OUT"/*.sh
echo "Pacchetto pronto in $OUT ($(du -h "$OUT/pannello.tar.gz" | cut -f1))."
echo "Sul server:  sudo ./installa-pannello.sh pannello.tar.gz nome.pubblico.del.server"
