#!/usr/bin/env bash
# Show which ports Nexo Clinic wants and what is already listening on this server.
#
#   sudo bash Scripts/check-ports.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"

require_command ss

show_port_plan
echo

check_one() {
  local port="$1" label="$2"
  if port_listening "$port"; then
    printf '  %-6s  IN USE  %-50s %s\n' "$port" "$label" "$(port_listener_detail "$port")"
  else
    printf '  %-6s  free    %s\n' "$port" "$label"
  fi
}

log "Port status on this server:"
check_one "$APP_PORT" "Nexo Clinic Web"
check_one "$PG_PORT" "Nexo Clinic PostgreSQL"
check_one 80 "HTTP (shared nginx)"
check_one 443 "HTTPS (shared nginx)"
check_one 18081 "TuTurno website (if that app shares this host)"
check_one 18082 "TuTurno API (if that app shares this host)"
check_one 55433 "TuTurno PostgreSQL (if that app shares this host)"
check_one 18080 "Amiguito API (if that app shares this host)"
check_one 55432 "Amiguito PostgreSQL (if that app shares this host)"

echo
log "Other sites on this server can keep using 80/443 — nginx routes by hostname."
log "If APP or DB ports are IN USE, pick free ones in Scripts/config/deploy.env:"
log "  APP_PORT=<free port>    PG_PORT=<free port>"
