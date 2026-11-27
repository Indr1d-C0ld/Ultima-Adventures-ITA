#!/bin/bash
# Pubblica il manuale di Ultima Adventures su https://<sito>/ultima-adventures/manuale/ (Apache, Debian)
# Uso:  sudo ./installa-manuale.sh        (dalla cartella che contiene web/ e ultima-adventures.conf)
set -euo pipefail
QUI="$(dirname "$(readlink -f "$0")")"
WEB=/var/www/html/ultima-adventures
[ "$(id -u)" -eq 0 ] || { echo "Esegui con sudo."; exit 1; }
[ -f "$QUI/web/index.html" ] && [ -f "$QUI/web/Manuale-Ultima-Adventures.pdf" ] || { echo "Mancano i file in $QUI/web"; exit 1; }

echo "== Manuale in $WEB/manuale"
install -d -o root -g root -m 755 "$WEB" "$WEB/manuale"
install -o root -g root -m 644 "$QUI/web/index.html" "$QUI/web/Manuale-Ultima-Adventures.pdf" "$WEB/manuale/"

echo "== Apache"
install -m 644 "$QUI/ultima-adventures.conf" /etc/apache2/conf-available/ultima-adventures.conf
a2enmod -q headers deflate >/dev/null
a2enconf -q ultima-adventures >/dev/null
apache2ctl configtest
systemctl reload apache2
echo
echo "Fatto: https://$(hostname -f)/ultima-adventures/manuale/  (o con il nome pubblico del sito)"
