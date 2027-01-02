#!/usr/bin/env bash
# Backs up everything a clinic would lose with the server: the database, the patient files, and the encryption keys
# that the saved payment and SMS keys need. Run on the server.
#
#   sudo bash Scripts/backup.sh               make a backup now
#   sudo bash Scripts/backup.sh --schedule    make one every night at 3, from now on
#
# Backups are locked with the password in /etc/nexoclinic/backup.password, which is made the first time. Keep a copy
# of it OUTSIDE this server, in a password manager: without it, no backup can be opened.
# A backup on the same server does not help when that server is lost: run fetch-backups.sh on your computer.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root
require_command docker openssl tar

PREFIX=backup
case "${1:-}" in
  "") ;;
  --before-deploy) PREFIX=before-deploy ;;
  --schedule)
    cat > /etc/systemd/system/nexoclinic-backup.service <<EOF
[Unit]
Description=Nexo Clinic backup

[Service]
Type=oneshot
ExecStart=/usr/bin/env bash "$SCRIPT_DIR/backup.sh"
EOF
    cat > /etc/systemd/system/nexoclinic-backup.timer <<'EOF'
[Unit]
Description=Nexo Clinic backup every night

[Timer]
OnCalendar=*-*-* 03:00:00
Persistent=true

[Install]
WantedBy=timers.target
EOF
    systemctl daemon-reload
    systemctl enable --now nexoclinic-backup.timer
    log "A backup is made every night at 3. Check it with: systemctl list-timers nexoclinic-backup.timer"
    ;;
  *) die "Unknown option: $1 (supported: --schedule)" ;;
esac

umask 077
if [[ ! -s "$BACKUP_PASSWORD_FILE" ]]; then
  mkdir -p "$(dirname "$BACKUP_PASSWORD_FILE")"
  openssl rand -hex 24 > "$BACKUP_PASSWORD_FILE"
  warn "Made a backup password in $BACKUP_PASSWORD_FILE. Copy it to your password manager now."
fi

mkdir -p "$BACKUP_DIR"
WORK="$(mktemp -d "$BACKUP_DIR/.work.XXXXXX")"
trap 'rm -rf "${WORK:?}"' EXIT
name="${PREFIX}-$(date +%Y%m%d-%H%M%S).tar.enc"

log "Backing up to $BACKUP_DIR/$name"
docker exec "$PG_CONTAINER" pg_dump -U "$PG_USER" -d "$PG_DB" --format=custom > "$WORK/database.dump"
[[ -s "$WORK/database.dump" ]] || die "The database copy is empty."
# PostgreSQL's own image is already here, so reading the files needs nothing else.
docker run --rm -v "${APP_DATA_VOLUME}:/data:ro" --entrypoint tar "$PG_IMAGE" -C /data -cf - . > "$WORK/files.tar"

# The super admin can choose another database on the website. That one is not in this container.
chosen="$(tar -xOf "$WORK/files.tar" ./database/connections.json 2>/dev/null | sed -nE 's/.*"ActiveId": *"([^"]+)".*/\1/p' || true)"
if [[ -n "$chosen" && "$chosen" != configuration ]]; then
  warn "The website uses another database than this server's own. THAT DATABASE IS NOT IN THIS BACKUP."
fi

tar -C "$WORK" -cf - database.dump files.tar \
  | openssl enc -aes-256-cbc -pbkdf2 -iter 600000 -md sha256 -salt -pass "file:$BACKUP_PASSWORD_FILE" -out "$WORK/backup"
mv "$WORK/backup" "$BACKUP_DIR/$name"

ls -1t "$BACKUP_DIR/${PREFIX}"-*.tar.enc | tail -n "+$((BACKUP_KEEP + 1))" | xargs -r rm -f --
log "Backup ready: $(du -h "$BACKUP_DIR/$name" | cut -f1)"
