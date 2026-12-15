#!/bin/bash
# Invia un comando alla console del server di gioco (tramite il pannello).
# Esempi: ultima-console save    ultima-console "bc Riavvio tra 5 minuti"    ultima-console online
FIFO=/opt/ultima-adventures/console.fifo
[ -p "$FIFO" ] || { echo "Pannello non attivo ($FIFO assente): systemctl start ultima-pannello"; exit 1; }
[ -n "${1:-}" ] || { echo "Uso: ultima-console <comando>   (help per l'elenco)"; exit 1; }
if [ ! -w "$FIFO" ]; then exec sudo -u ultima "$0" "$@"; fi
case "$*" in *$'\n'*|*$'\r'*) echo "Il comando non può contenere a capo."; exit 1;; esac
# con il pannello fermo nessuno legge la FIFO: senza timeout la scrittura resterebbe bloccata per sempre
timeout 5 bash -c 'printf "%s\n" "$1" > "$2"' _ "$*" "$FIFO" || { echo "Il pannello non risponde (FIFO non letta)."; exit 1; }

echo "Inviato: $*   (esito nella Console del pannello, oppure: journalctl -u ultima-pannello -n 20)"
echo "Nota: se il server di gioco è spento il comando viene ignorato; si accende dal pannello."
