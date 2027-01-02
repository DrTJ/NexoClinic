#!/usr/bin/env bash
# Run PostgreSQL in Docker on the Fedora host.
# Binds to localhost only — not exposed through the firewall.
#
#   sudo bash Scripts/02-install-postgres.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root
ensure_docker
ensure_docker_network

[[ -n "$PG_PASSWORD" ]] || die "Set PG_PASSWORD (or DB_PASSWORD) in $DEPLOY_ENV or export it."

if docker inspect "$PG_CONTAINER" >/dev/null 2>&1; then
  log "PostgreSQL container '$PG_CONTAINER' already exists — starting it"
  docker start "$PG_CONTAINER" >/dev/null
  docker network connect "$DOCKER_NETWORK" "$PG_CONTAINER" 2>/dev/null || true
else
  docker rm "$PG_CONTAINER" 2>/dev/null || true
  ensure_port_available "$PG_PORT" "Nexo Clinic PostgreSQL" "$PG_CONTAINER"

  log "Creating PostgreSQL container '$PG_CONTAINER' on 127.0.0.1:${PG_PORT}"
  docker run -d \
    --name "$PG_CONTAINER" \
    --network "$DOCKER_NETWORK" \
    -e POSTGRES_DB="$PG_DB" \
    -e POSTGRES_USER="$PG_USER" \
    -e POSTGRES_PASSWORD="$PG_PASSWORD" \
    -p "127.0.0.1:${PG_PORT}:5432" \
    -v "${PG_DATA_VOLUME}:/var/lib/postgresql/data" \
    --log-opt "max-size=${LOG_MAX_SIZE}" --log-opt "max-file=${LOG_MAX_FILES}" \
    --restart unless-stopped \
    "$PG_IMAGE"
fi

log "Waiting for PostgreSQL to accept connections (up to 60s)"
ready=0
for _ in $(seq 1 30); do
  if docker exec "$PG_CONTAINER" pg_isready -U "$PG_USER" -d "$PG_DB" &>/dev/null; then
    ready=1
    break
  fi
  sleep 2
done

[[ "$ready" -eq 1 ]] || die "PostgreSQL did not become ready — check: docker logs $PG_CONTAINER"

log "PostgreSQL is ready. 04-deploy-app.sh creates the tables when it is empty."
