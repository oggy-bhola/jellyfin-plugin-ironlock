#!/usr/bin/env bash
set -euo pipefail
if [[ $# -ne 1 || ${EUID:-$(id -u)} -ne 0 ]]; then
  echo "Run as root with the path to the trusted IRON LOCK zip." >&2
  exit 1
fi
archive=$1
target=/var/lib/jellyfin/plugins/IronLock_0.2.0.3
[[ -f "$archive" ]] || { echo "Archive not found." >&2; exit 1; }
[[ ! -e "$target" ]] || { echo "Target already exists; inspect it before replacing." >&2; exit 1; }
unzip -tq "$archive" >/dev/null
unzip -Z1 "$archive" | grep -qx 'Jellyfin.Plugin.IronLock.dll'
unzip -Z1 "$archive" | grep -qx 'meta.json'
systemctl stop jellyfin
trap 'systemctl start jellyfin' EXIT
install -d -o jellyfin -g jellyfin -m 0750 "$target"
unzip -p "$archive" Jellyfin.Plugin.IronLock.dll > "$target/Jellyfin.Plugin.IronLock.dll"
unzip -p "$archive" meta.json > "$target/meta.json"
chown jellyfin:jellyfin "$target/Jellyfin.Plugin.IronLock.dll" "$target/meta.json"
chmod 0640 "$target/Jellyfin.Plugin.IronLock.dll" "$target/meta.json"
echo "Files installed. Jellyfin will start on exit."
