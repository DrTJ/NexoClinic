#!/usr/bin/env bash
# Builds the website and runs it bound to localhost. The running site is only stopped after the new version is
# built, a backup is made and the database is checked. If the new version does not answer, the old one comes back.
#
#   sudo bash Scripts/04-deploy-app.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root
ensure_docker
ensure_docker_network
ensure_env_file

for part in Dockerfile .dockerignore DAL Website; do
  [[ -e "$REPO_ROOT/$part" ]] || die "$part not found in $REPO_ROOT"
done

# Reclaims space when the disk is getting full, and stops if it stays critically full. See common.sh.
guard_disk_space
ensure_build_swap
if [[ "${PRUNE_BUILD_CACHE:-0}" == "1" ]]; then
  log "Pruning the Docker build cache before the build (--prune-cache)"
  docker builder prune -af >/dev/null || true
fi

# Kept until the new version answers, so there is something to go back to.
PREVIOUS_IMAGE="${APP_IMAGE%:*}:previous"
if docker image inspect "$APP_IMAGE" >/dev/null 2>&1; then docker tag "$APP_IMAGE" "$PREVIOUS_IMAGE"; fi

log "Building $APP_IMAGE (one processor at a time; it can be quiet for a while on a small server)"
DOCKER_BUILDKIT=1 docker build --progress=plain -t "$APP_IMAGE" "$REPO_ROOT"

# From here on, a failure leaves the running site as it is: keep its image under the usual name.
keep_running_site() {
  if docker image inspect "$PREVIOUS_IMAGE" >/dev/null 2>&1; then docker tag "$PREVIOUS_IMAGE" "$APP_IMAGE"; fi
  die "$1 Nothing was deployed, and the running site was not touched."
}

# The app does not run as root, so a new volume must belong to its user.
docker run --rm --user 0 -v "${APP_DATA_VOLUME}:/app/App_Data" --entrypoint chown "$APP_IMAGE" 1654:1654 /app/App_Data \
  || keep_running_site "The folder for patient files could not be prepared."
bash "$SCRIPT_DIR/backup.sh" --before-deploy || keep_running_site "The backup failed."
run_app_once prepare-database || keep_running_site "The database does not fit this version (see the lines above)."

start_app() {
  docker run -d \
    --name "$APP_CONTAINER" \
    --network "$DOCKER_NETWORK" \
    --env-file "$ENV_FILE" \
    -e "ASPNETCORE_HTTP_PORTS=${APP_CONTAINER_PORT}" \
    -p "127.0.0.1:${APP_PORT}:${APP_CONTAINER_PORT}" \
    -v "${APP_DATA_VOLUME}:/app/App_Data" \
    --log-opt "max-size=${LOG_MAX_SIZE}" --log-opt "max-file=${LOG_MAX_FILES}" \
    --restart unless-stopped \
    "$1" >/dev/null
}

# A container's log is deleted with the container. Keep a copy: the lines from just before a deploy are the ones
# wanted when somebody reports a problem from that hour. The last 10 are kept.
LOG_KEEP_DIR="${LOG_KEEP_DIR:-/var/log/nexoclinic}"
remove_app() {
  docker inspect "$APP_CONTAINER" >/dev/null 2>&1 || return 0
  docker stop "$APP_CONTAINER" >/dev/null 2>&1 || true
  mkdir -p "$LOG_KEEP_DIR"
  chmod 750 "$LOG_KEEP_DIR"
  docker logs "$APP_CONTAINER" 2>&1 | gzip > "$LOG_KEEP_DIR/${APP_CONTAINER}-$(date +%Y%m%d-%H%M%S).log.gz" || warn "Could not keep the log"
  ls -1t "$LOG_KEEP_DIR/${APP_CONTAINER}"-*.log.gz 2>/dev/null | tail -n +11 | xargs -r rm -f --
  docker rm "$APP_CONTAINER" >/dev/null
}

# Without --max-time, curl can wait forever on a connection that Docker accepted before the app listens.
wait_for_app() {
  for _ in $(seq 1 60); do
    if curl -sf --connect-timeout 2 --max-time 5 "http://127.0.0.1:${APP_PORT}/health" >/dev/null 2>&1; then return 0; fi
    sleep 2
  done
  docker logs --tail 40 "$APP_CONTAINER" 2>&1 | sed 's/^/    /' || true
  return 1
}

log "Replacing the running site"
remove_app
ensure_port_available "$APP_PORT" "Nexo Clinic website" "$APP_CONTAINER"
start_app "$APP_IMAGE"
if ! wait_for_app; then
  docker image inspect "$PREVIOUS_IMAGE" >/dev/null 2>&1 || die "The website did not answer within 2 minutes, and there is no previous version. See the lines above."
  warn "The new version did not answer within 2 minutes. Going back to the previous one."
  remove_app
  docker tag "$PREVIOUS_IMAGE" "$APP_IMAGE"
  start_app "$APP_IMAGE"
  wait_for_app || die "The previous version does not answer either. Check: docker logs $APP_CONTAINER"
  die "The new version failed (see the lines above), so the previous version is running again."
fi

log "The website answers at http://127.0.0.1:${APP_PORT}/health"
trim_build_cache
docker image prune -f >/dev/null 2>&1 || true
