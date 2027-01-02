#!/usr/bin/env bash
# Proves that a backup can really be restored, on this computer, without touching the server:
#   1. the file opens with your password;
#   2. the database loads into a throwaway PostgreSQL 16, and it has people, clinics and patients in it;
#   3. every patient file that the database mentions is there;
#   4. the encryption keys that the saved payment and SMS keys need are there.
# Everything it unpacks is removed at the end.
#
#   Scripts/prove-backup.sh ~/NexoClinic-Backups/backup-20270101-030000.tar.enc
#
# It asks for the backup password (/etc/nexoclinic/backup.password on the server); or set BACKUP_PASSWORD.
# Needs: Docker (running), openssl, tar and python3. Without Docker, set PGHOST, PGPORT, PGUSER and PGPASSWORD for a
# PostgreSQL 16 you already have and add --local: it creates and drops one database there whose name starts with
# nexoclinic_prove_. Never point it at the live server.
set -euo pipefail

LOCAL=0; BACKUP=""
while [[ $# -gt 0 ]]; do
  case "$1" in
    --local) LOCAL=1; shift ;;
    -h|--help) sed -n '2,/^set -euo/p' "$0" | sed '$d; s/^# \{0,1\}//'; exit 0 ;;
    -*) echo "Unknown option: $1" >&2; exit 2 ;;
    *) BACKUP="$1"; shift ;;
  esac
done
[[ -f "$BACKUP" ]] || { echo "Give a backup file, for example: Scripts/prove-backup.sh ~/NexoClinic-Backups/backup-....tar.enc" >&2; exit 2; }
for tool in openssl tar python3; do command -v "$tool" >/dev/null || { echo "$tool is needed." >&2; exit 2; }; done

umask 077
WORK="$(mktemp -d)"; CONTAINER=""; DB="nexoclinic_prove_$$"; CREATED=0; PROBLEMS=0
cleanup() {
  if [[ -n "$CONTAINER" ]]; then docker rm -f "$CONTAINER" >/dev/null 2>&1 || true; fi
  if [[ "$CREATED" -eq 1 ]]; then dropdb --if-exists "$DB" >/dev/null 2>&1 || true; fi
  rm -rf "${WORK:?}"
}
trap cleanup EXIT
ok() { echo "  ok       $*"; }
problem() { echo "  PROBLEM  $*"; PROBLEMS=$((PROBLEMS + 1)); }

echo "== 1. The file"
if [[ -z "${BACKUP_PASSWORD:-}" ]]; then read -rsp "  Backup password: " BACKUP_PASSWORD; echo; fi
export BACKUP_PASSWORD
openssl enc -d -aes-256-cbc -pbkdf2 -iter 600000 -md sha256 -pass env:BACKUP_PASSWORD -in "$BACKUP" -out "$WORK/backup.tar" 2>/dev/null \
  && tar -C "$WORK" -xf "$WORK/backup.tar" database.dump files.tar 2>/dev/null \
  || { problem "it does not open: the password is wrong or the file is damaged"; exit 1; }
ok "opens with this password, $(du -h "$BACKUP" | cut -f1 | tr -d ' ')"

echo "== 2. The database"
if [[ "$LOCAL" -eq 0 ]]; then
  docker info >/dev/null 2>&1 || { echo "Start Docker, or use --local (see --help)." >&2; exit 2; }
  CONTAINER="nexoclinic-prove-$$"
  docker run -d --rm --name "$CONTAINER" -e POSTGRES_PASSWORD=prove postgres:16-alpine >/dev/null
  # Over TCP: while the image sets itself up it only answers on its own socket.
  for _ in $(seq 1 60); do docker exec "$CONTAINER" pg_isready -h 127.0.0.1 -U postgres >/dev/null 2>&1 && break; sleep 1; done
  docker exec "$CONTAINER" createdb -U postgres "$DB"
  restore() { docker exec -i "$CONTAINER" pg_restore -U postgres -d "$DB" --no-owner --no-privileges --exit-on-error < "$WORK/database.dump"; }
  ask() { docker exec "$CONTAINER" psql -U postgres -d "$DB" -Atc "$1"; }
else
  createdb "$DB"; CREATED=1
  restore() { pg_restore -d "$DB" --no-owner --no-privileges --exit-on-error "$WORK/database.dump"; }
  ask() { psql -d "$DB" -Atc "$1"; }
fi
restore || { problem "the database does not load"; exit 1; }
people="$(ask 'select count(*) from dbo."AspNetUsers"')"; clinics="$(ask 'select count(*) from dbo."Clinics"')"
patients="$(ask 'select count(*) from dbo."Patients"')"; visits="$(ask 'select count(*) from dbo."Visits"')"
if [[ "$people" -gt 0 && "$clinics" -gt 0 ]]; then ok "$people accounts, $clinics clinics, $patients patients, $visits visits. Compare the numbers with the site."
else problem "$people accounts, $clinics clinics, $patients patients, $visits visits: that is not your data"; fi

echo "== 3. Patient files"
ask 'select "FilePath" from dbo."PatientDocuments" where not "IsDeleted"' > "$WORK/wanted"
tar -tf "$WORK/files.tar" > "$WORK/present"
python3 -I - "$WORK/wanted" "$WORK/present" <<'PY' || PROBLEMS=$((PROBLEMS + 1))
import os, sys
# The database holds the path on the server; the name at its end is unique.
present = {os.path.basename(line.rstrip("\n")) for line in open(sys.argv[2], encoding="utf-8")}
wanted = [os.path.basename(line.strip().replace("\\", "/")) for line in open(sys.argv[1], encoding="utf-8") if line.strip()]
missing = [name for name in wanted if name not in present]
print(f"  {'PROBLEM ' if missing else 'ok      '} {len(wanted) - len(missing)} of {len(wanted)} patient files are there")
sys.exit(1 if missing else 0)
PY

echo "== 4. The encryption keys"
ask 'select "Secret" from dbo."GatewaySettings" where "Secret" <> '"''" > "$WORK/secrets"
python3 -I - "$WORK/secrets" "$WORK/present" <<'PY' || PROBLEMS=$((PROBLEMS + 1))
import base64, re, sys, uuid
keys = set(re.findall(r"/key-([0-9a-f-]{36})\.xml", open(sys.argv[2], encoding="utf-8").read()))
if not keys:
    print("  PROBLEM  there are no keys in it")
    sys.exit(1)
# Every encrypted value starts with the number of the key that it needs.
need = [str(uuid.UUID(bytes_le=base64.urlsafe_b64decode(line.strip()[:40])[4:20])) for line in open(sys.argv[1]) if line.strip()]
missing = [key for key in need if key not in keys]
print(f"  {'PROBLEM ' if missing else 'ok      '} {len(need) - len(missing)} of {len(need)} saved payment and SMS keys can be read")
sys.exit(1 if missing else 0)
PY

echo
if [[ "$PROBLEMS" -eq 0 ]]; then echo "This backup can be restored."
else echo "$PROBLEMS problem(s) above. Do not rely on this backup until they are solved."; exit 1; fi
