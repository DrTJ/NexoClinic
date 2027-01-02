#!/usr/bin/env bash
# Copies backups from the server to this computer, so that losing the server does not lose the backups too.
# Run it on your own machine. It reads the server's address from Scripts/config/deploy.env and changes
# nothing on the server.
#
#   Scripts/fetch-backups.sh                     the newest backup
#   Scripts/fetch-backups.sh --all               every backup on the server that is not here yet
#   Scripts/fetch-backups.sh --to /Volumes/Disk  another folder (default: ~/NexoClinic-Backups)
#   Scripts/fetch-backups.sh --prove             then restore the newest one here to prove that it works
#   Scripts/fetch-backups.sh --password PASS     the SSH password, if you do not use a key
#
# The files hold patients' data. They are locked with the backup password of the server (see backup.sh). Keep that
# password in a password manager, and never keep these files in the project folder. Old copies are never deleted here; remove them yourself.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TO="$HOME/NexoClinic-Backups"; ALL=0; PROVE=0; GIVEN_PASSWORD=""
while [[ $# -gt 0 ]]; do
  case "$1" in
    --all) ALL=1; shift ;;
    --prove) PROVE=1; shift ;;
    --to) TO="${2:?--to needs a folder}"; shift 2 ;;
    --password) GIVEN_PASSWORD="${2:?--password needs a value}"; shift 2 ;;
    -h|--help) sed -n '2,/^set -euo/p' "$0" | sed '$d; s/^# \{0,1\}//'; exit 0 ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
if [[ -n "$GIVEN_PASSWORD" ]]; then REMOTE_PASSWORD="$GIVEN_PASSWORD"; export REMOTE_PASSWORD; fi
[[ -n "$REMOTE_HOST" ]] || die "Set REMOTE_HOST in $DEPLOY_ENV"

mkdir -p "$TO"
chmod 700 "$TO" 2>/dev/null || true
TO="$(cd "$TO" && pwd)"
case "$TO/" in "$REPO_ROOT"/*) die "Choose a folder outside the project: these files hold patients' data." ;; esac

trap close_remote_session EXIT
open_remote_session

# Newest first: the names carry the date. Only names of this exact shape are used in later commands.
names="$(remote_ssh "sudo ls -1 '$BACKUP_DIR'" | tr -d '\r' | grep -E '^backup-[0-9]{8}-[0-9]{6}\.tar\.enc$' | sort -r || true)"
[[ -n "$names" ]] || die "There is no backup on the server. Make one there: sudo bash Scripts/backup.sh --schedule"
newest="$(head -n 1 <<< "$names")"
if [[ "$ALL" -eq 0 ]]; then names="$newest"; fi

checksum() { if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1"; else shasum -a 256 "$1"; fi | cut -d' ' -f1; }

while read -r name <&3; do
  if [[ -f "$TO/$name" ]]; then log "$name is already here"; continue; fi
  log "Copying $name"
  remote_ssh "sudo cat '$BACKUP_DIR/$name'" < /dev/null > "$TO/$name.part"
  there="$(remote_ssh "sudo sha256sum '$BACKUP_DIR/$name'" < /dev/null | cut -d' ' -f1)"
  if [[ -z "$there" || "$there" != "$(checksum "$TO/$name.part")" ]]; then
    rm -f "${TO:?}/${name:?}.part"
    die "$name did not arrive whole. Run the script again."
  fi
  chmod 600 "$TO/$name.part"
  mv "$TO/$name.part" "$TO/$name"
done 3<<< "$names"

log "Newest backup: $TO/$newest"
if [[ "$PROVE" -eq 1 ]]; then bash "$SCRIPT_DIR/prove-backup.sh" "$TO/$newest"; else
  log "Prove that it can be restored: bash Scripts/prove-backup.sh '$TO/$newest'"
fi
