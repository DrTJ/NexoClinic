#!/usr/bin/env bash
# List all Identity users in the Nexo Clinic database (run ON the server).
#
# Usage (on the server):
#   sudo bash /opt/nexoclinic/Scripts/list-users.sh
#
# Prefer the local wrapper instead:
#   bash Scripts/list-users-from-local.sh
#
# It shows who can sign in, and never a password.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"

require_command docker

container_running "$PG_CONTAINER" \
  || die "PostgreSQL container '$PG_CONTAINER' is not running."

log "Users in database '${PG_DB}' (container ${PG_CONTAINER})"
# Inside the container, PostgreSQL trusts its own superuser, so no password is needed.
docker exec -i "$PG_CONTAINER" psql -U "$PG_USER" -d "$PG_DB" -v ON_ERROR_STOP=1 <<'SQL'
\pset border 2
SELECT
  u."Email",
  u."UserName",
  COALESCE((
    SELECT string_agg(r."Name", ', ' ORDER BY r."Name")
    FROM dbo."AspNetUserRoles" ur JOIN dbo."AspNetRoles" r ON r."Id" = ur."RoleId"
    WHERE ur."UserId" = u."Id"), '—') AS "Roles",
  COALESCE(c."ClinicTitle", '—') AS "Clinic",
  CASE WHEN u."LockoutEnd" > NOW() THEN 'locked' ELSE 'ok' END AS "State"
FROM dbo."AspNetUsers" u
LEFT JOIN dbo."Clinics" c ON c."ClinicId" = u."ClinicId"
ORDER BY c."ClinicTitle" NULLS FIRST, u."Email";
SQL
