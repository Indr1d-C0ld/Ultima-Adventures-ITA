#!/bin/bash
# Ultima Adventures (ITA) - avvio del client su Linux.
# Uso: ./gioca.sh            collegamento al server pubblico (Profili/internet.json)
#      ./gioca.sh <profilo>  un altro profilo in Profili/ (per esempio lan o locale, se li hai aggiunti)
BASE="$(cd "$(dirname "$(readlink -f "$0")")" && pwd)"
PROF="${1:-internet}"
case "$PROF" in */*|.*) echo "Profilo non valido: $PROF"; exit 1;; esac
[ -f "$BASE/Profili/$PROF.json" ] || { echo "Profilo sconosciuto: $PROF (manca Profili/$PROF.json)"; exit 1; }
chmod +x "$BASE/Client-Linux/TazUO" 2>/dev/null
cd "$BASE/Client-Linux" || exit 1
exec ./TazUO -settings "$BASE/Profili/$PROF.json" -uopath "$BASE/Dati" -profilespath "$BASE/Profili/Personaggi"
