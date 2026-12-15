#!/bin/bash
# Crea la voce "Ultima Adventures" nel menu delle applicazioni (Debian/GNOME/KDE/XFCE),
# una per ogni profilo presente in Profili/ (di base solo Internet).
BASE="$(cd "$(dirname "$(readlink -f "$0")")" && pwd)"
APPS="$HOME/.local/share/applications"; mkdir -p "$APPS"
ICON="$BASE/Client-Linux/ultima.png"; [ -f "$ICON" ] || ICON=applications-games
for f in "$BASE"/Profili/*.json; do
  id=$(basename "$f" .json)
  case "$id" in internet) label="";; lan) label=" (Rete di casa)";; locale) label=" (Questo PC)";; *) label=" ($id)";; esac
  cat > "$APPS/ultima-adventures-$id.desktop" <<DESK
[Desktop Entry]
Type=Application
Name=Ultima Adventures$label
Comment=Gioca a Ultima Adventures in italiano
Exec="$BASE/gioca.sh" $id
Path=$BASE
Icon=$ICON
Terminal=false
Categories=Game;RolePlaying;
DESK
done
# voci delle versioni precedenti per profili che non ci sono più
for d in "$APPS"/ultima-adventures-*.desktop; do
  id=$(basename "$d" .desktop); id=${id#ultima-adventures-}
  [ -f "$BASE/Profili/$id.json" ] || rm -f "$d"
done
chmod +x "$BASE/gioca.sh" "$BASE/Client-Linux/TazUO"
update-desktop-database "$APPS" >/dev/null 2>&1
echo "Fatto: cerca \"Ultima Adventures\" nel menu delle applicazioni."
