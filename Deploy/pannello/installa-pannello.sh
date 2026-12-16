#!/bin/bash
# Installa (o aggiorna) il pannello di amministrazione di Ultima Adventures su un server Debian
# già installato con server-debian/installa-server.sh (servizio, utente 'ultima', /opt/ultima-adventures).
# Il server di gioco diventa un processo del pannello: parte con lui (anche al boot) e si riavvia da solo dopo
# un crash. Con "avvio_automatico": false in config.json si accende invece a richiesta dal pannello.
# Uso:  sudo ./installa-pannello.sh  [pannello.tar.gz]  [indirizzo-pubblico]
# Il pacchetto si crea con crea-pacchetto.sh. Il pannello sarà su https://<indirizzo>/ultima-admin/ (Apache).
set -euo pipefail
umask 027
QUI="$(dirname "$(readlink -f "$0")")"
ARCHIVIO="${1:-$QUI/pannello.tar.gz}"
INDIRIZZO="${2:-}"
DEST=/opt/ultima-adventures; SRV=$DEST/Server; P=$DEST/pannello
UTENTE=ultima; ORA=$(date +%Y%m%d-%H%M)

[ "$(id -u)" -eq 0 ] || { echo "Esegui con sudo."; exit 1; }
[ -f "$ARCHIVIO" ] || { echo "Archivio non trovato: $ARCHIVIO"; exit 1; }
[ -d "$SRV" ] || { echo "Server non trovato in $SRV"; exit 1; }

echo "== Pacchetti Python (aiohttp, psutil)"
apt-get install -y -qq python3-aiohttp python3-psutil >/dev/null

if systemctl list-unit-files ultima-pannello.service >/dev/null 2>&1 && systemctl is-active -q ultima-pannello; then
  echo "== Arresto del pannello (se il gioco è acceso: salva il mondo e lo riaccende dopo)"
  systemctl stop ultima-pannello
fi
if systemctl is-active -q ultima-adventures 2>/dev/null; then
  echo "== Arresto del vecchio servizio ultima-adventures (salva il mondo)"
  systemctl stop ultima-adventures
fi
if systemctl is-enabled -q ultima-adventures 2>/dev/null; then
  echo "== Disattivo l'avvio automatico del gioco: d'ora in poi lo accende il pannello"
  systemctl disable -q ultima-adventures
fi
if [ -f /etc/systemd/system/ultima-adventures.service ]; then
  # un'unità disattivata ma presente risulterebbe "spenta" (guasto) nella sala macchine della landing
  echo "== Tolgo il vecchio servizio da systemd (copia in $DEST/vecchio-ultima-adventures.service)"
  mv /etc/systemd/system/ultima-adventures.service "$DEST/vecchio-ultima-adventures.service"
  systemctl daemon-reload
fi

echo "== Copia di sicurezza dei salvataggi e degli script che cambiano"
mkdir -p /var/backups/ultima-adventures
tar -czf "/var/backups/ultima-adventures/salvataggi-$ORA-prima-del-pannello.tar.gz" -C "$SRV" Saves
mkdir -p "$DEST/script-prima-del-pannello-$ORA"
tar -czf "$DEST/script-prima-del-pannello-$ORA/Scripts.tar.gz" -C "$SRV" Scripts

TMP=$(mktemp -d); trap 'rm -rf "$TMP"' EXIT
tar -xzf "$ARCHIVIO" -C "$TMP"

echo "== Script del server (tutti, dal repository; i precedenti sono in $DEST/script-prima-del-pannello-$ORA)"
tar -cf - -C "$TMP/script" Scripts | tar -xf - -C "$SRV" --no-same-owner --no-same-permissions
chown -R $UTENTE:$UTENTE "$SRV/Scripts"
find "$SRV/Scripts" -type f -name '*.cs' -exec chmod 644 {} +
if [ -d "$TMP/dati" ]; then
  echo "== Dati del gioco (parole chiave italiane dei dialoghi, guida in gioco)"
  ( cd "$TMP/dati" && find Data -type f -print0 ) | while IFS= read -r -d '' f; do
    if [[ "$f" == Data/Guida/* ]] && [ -f "$SRV/$f" ] && ! cmp -s "$TMP/dati/$f" "$SRV/$f"; then
      # modificata dal pannello? si aggiorna solo se è una versione già pubblicata
      if ! grep -q "^$(md5sum < "$SRV/$f" | cut -d' ' -f1)  $f\$" "$TMP/dati/guida-versioni.md5"; then
        echo "   $f modificata dal pannello: lasciata com'è"
        continue
      fi
    fi
    install -D -o $UTENTE -g $UTENTE -m 644 "$TMP/dati/$f" "$SRV/$f"
  done
fi


echo "== Correzioni ai testi (idempotenti: le modifiche fatte dal pannello restano)"
INFO="$SRV/Info"
[ -f "$INFO/News.txt" ] && sed -i 's/\[changecharacters: cambia personaggio/[ChangeCharacter: cambia personaggio/' "$INFO/News.txt"
[ -f "$INFO/News.en.txt" ] && sed -i 's/\[changecharacters:  change you character/[ChangeCharacter:   change your character/' "$INFO/News.en.txt"
[ -f "$INFO/Rules.txt" ] && sed -i 's/incustodita per 45 giorni/incustodita per 60 giorni/' "$INFO/Rules.txt"
[ -f "$INFO/Rules.en.txt" ] && sed -i 's/unattended for 45 days/unattended for 60 days/' "$INFO/Rules.en.txt"
G="$SRV/Data/Guida/11-progressione.txt"
[ -f "$G" ] && sed -i 's|un.abilità: di. "addestra" o "insegna"\.|un'"'"'abilità: di'"'"' "addestra" per l'"'"'elenco, oppure "addestra" e il nome dell'"'"'abilità (per esempio "addestra magia") per il prezzo.|' "$G"
# la cronaca dei banditori conteneva la storia dello shard inglese originale: si azzera una volta sola
if [ ! -f "$SRV/Data/cronaca-azzerata.txt" ]; then
  echo "== Cronaca dei banditori azzerata (una tantum)"
  for f in adventures quests battles deaths journies misc murderers; do
    [ -f "$INFO/$f.txt" ] && : > "$INFO/$f.txt"
  done
  date -Iseconds > "$SRV/Data/cronaca-azzerata.txt"; chown $UTENTE:$UTENTE "$SRV/Data/cronaca-azzerata.txt"
fi

if [ -n "$INDIRIZZO" ]; then

  echo "$INDIRIZZO" > "$SRV/Data/indirizzo-pubblico.txt"; chown $UTENTE:$UTENTE "$SRV/Data/indirizzo-pubblico.txt"
fi
[ -n "$INDIRIZZO" ] || INDIRIZZO=$(cat "$SRV/Data/indirizzo-pubblico.txt" 2>/dev/null || hostname -f)

echo "== Pannello in $P"
mkdir -p "$P"
rm -rf "$P/pannello" "$P/static" "$P/strumenti" "$P/mappe"
cp -a "$TMP/Pannello/pannello" "$TMP/Pannello/static" "$TMP/Pannello/strumenti" "$TMP/Pannello/impostazioni-meta.json" "$P/"
cp -a "$TMP/mappe" "$P/mappe"
if [ ! -f "$P/config.json" ]; then
  sed "s|nome.dyndns.esempio|$INDIRIZZO|" "$QUI/config.esempio.json" > "$P/config.json"; chmod 640 "$P/config.json"
fi
chown -R $UTENTE:$UTENTE "$P"
chmod 750 "$P"

echo "== Backup notturno (coerente, gestito dal pannello) e permessi dei file sensibili"
install -o $UTENTE -g $UTENTE -m 755 "$QUI/backup-salvataggi.sh" "$DEST/backup-salvataggi.sh"
install -m 644 "$QUI/ultima-backup.service" /etc/systemd/system/ultima-backup.service
# impronte delle password e salvataggi: niente lettura per gli altri utenti (siti web compresi)
chown $UTENTE:$UTENTE /var/backups/ultima-adventures
chmod 750 /var/backups/ultima-adventures
find /var/backups/ultima-adventures -maxdepth 1 -type f -exec chown $UTENTE:$UTENTE {} + -exec chmod 640 {} +
for d in "$SRV/Saves" "$SRV/Backups"; do [ -d "$d" ] && chmod -R o-rwx "$d"; done
chmod 600 "$SRV/Data/pannello-token.txt" 2>/dev/null || true

echo "== Servizio, console e Apache"
install -m 755 "$QUI/console-server.sh" /usr/local/bin/ultima-console
install -m 644 "$QUI/ultima-pannello.service" /etc/systemd/system/ultima-pannello.service

install -m 644 "$QUI/ultima-pannello.conf" /etc/apache2/conf-available/ultima-pannello.conf
a2enmod -q proxy proxy_http headers >/dev/null
a2enconf -q ultima-pannello >/dev/null
apache2ctl configtest
systemctl reload apache2

systemctl daemon-reload
systemctl enable -q ultima-pannello
systemctl restart ultima-pannello
sleep 2
systemctl is-active -q ultima-pannello && echo "Pannello attivo." || { echo "Il pannello non è partito:"; journalctl -u ultima-pannello -n 30 --no-pager; exit 1; }
echo
echo "Fatto."
echo "  Pannello:  https://$INDIRIZZO/ultima-admin/   (accesso con un account del gioco di livello Administrator)"
echo "  Il server di gioco parte insieme al pannello: il primo avvio compila gli script (1-2 minuti)."
echo "  Log:       journalctl -u ultima-pannello -f"
echo "  Comandi:   ultima-console save | ultima-console online"
echo "  Backup:    il backup notturno continua; dal pannello si creano, scaricano e ripristinano."
