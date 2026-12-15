#!/bin/bash
# Backup notturno dei salvataggi di Ultima Adventures (ultima-backup.timer, utente ultima).
# Con il pannello installato: backup coerente fatto dal pannello (sospende i salvataggi automatici del gioco
# durante la copia, scrive un file .parziale e lo rinomina solo se completo, ruota solo i notturni: ultimi 14).
# Senza pannello (vecchia installazione): copia semplice, sempre .parziale + rinomina.
set -euo pipefail
umask 027
DEST=/opt/ultima-adventures; OUT=/var/backups/ultima-adventures; P=$DEST/pannello
if [ -f "$P/pannello/backup_notturno.py" ] && [ -f "$P/config.json" ]; then
  cd "$P"
  exec timeout 30m /usr/bin/python3 -m pannello.backup_notturno --config "$P/config.json"
fi
NOME="$OUT/salvataggi-$(date +%Y%m%d-%H%M).tar.gz"
trap 'rm -f "$NOME.parziale"' EXIT
timeout 30m tar -czf "$NOME.parziale" -C "$DEST/Server" Saves
tar -tzf "$NOME.parziale" Saves/Accounts/accounts.xml >/dev/null
chmod 640 "$NOME.parziale"
mv "$NOME.parziale" "$NOME"
trap - EXIT
# solo i notturni (nome senza etichetta), e solo dopo un archivio riuscito
ls -1t "$OUT"/salvataggi-*.tar.gz | grep -E '/salvataggi-[0-9]{8}-[0-9]{4}\.tar\.gz$' | tail -n +15 | xargs -r rm -f
