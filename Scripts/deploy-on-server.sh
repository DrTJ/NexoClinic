#!/usr/bin/env bash
# Full deploy on the Fedora server (run after 01-server-setup.sh).
#
# Assumes DAL, Website, Dockerfile and .dockerignore are already under $APP_ROOT (git clone, or deploy-from-local.sh).
#
#   sudo bash Scripts/deploy-on-server.sh [--tls] [--skip-db] [--skip-nginx] [--configure-nginx] [--prune-cache]
#
# Nginx is only touched when --tls or --configure-nginx is passed (or on first
# install with no existing site config). Routine app updates should use
# Scripts/update.sh or deploy-from-local.sh --skip-db (both skip nginx).
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root

ENABLE_TLS=0
SKIP_DB=0
SKIP_NGINX=0
CONFIGURE_NGINX=0
PRUNE_BUILD_CACHE=0
for arg in "$@"; do
  case "$arg" in
    --tls)              ENABLE_TLS=1; CONFIGURE_NGINX=1 ;;
    --skip-db)          SKIP_DB=1 ;;
    --skip-nginx)       SKIP_NGINX=1 ;;
    --configure-nginx)  CONFIGURE_NGINX=1 ;;
    --prune-cache)      PRUNE_BUILD_CACHE=1 ;;
    *) die "Unknown option: $arg (use --tls, --skip-db, --skip-nginx, --configure-nginx, --prune-cache)" ;;
  esac
done
# Exported so 04-deploy-app.sh can clear the Docker build cache before building.
export PRUNE_BUILD_CACHE

log "Deploying Nexo Clinic to Fedora (APP_ROOT=$APP_ROOT)"

ensure_server_prerequisites
show_port_plan

prompt_db_password_once
sync_db_password_to_env_file

if [[ "$SKIP_DB" -eq 0 ]]; then
  bash "$SCRIPT_DIR/02-install-postgres.sh"
else
  log "Skipping database steps (--skip-db)"
fi

bash "$SCRIPT_DIR/04-deploy-app.sh"

if [[ "$MANAGE_NGINX" == "1" ]]; then
  if [[ "$SKIP_NGINX" -eq 1 ]]; then
    log "Skipping nginx (--skip-nginx) — HTTPS config left unchanged"
  elif [[ "$CONFIGURE_NGINX" -eq 1 ]]; then
    if [[ "$ENABLE_TLS" -eq 1 ]]; then
      bash "$SCRIPT_DIR/06-configure-nginx.sh" --tls
    else
      bash "$SCRIPT_DIR/06-configure-nginx.sh"
    fi
  elif [[ ! -f "$NGINX_CONF" ]]; then
    log "No nginx site config yet — installing HTTP vhost (run with --tls after DNS is ready)"
    bash "$SCRIPT_DIR/06-configure-nginx.sh"
  else
    log "Leaving nginx unchanged (use --configure-nginx or --tls to update vhosts)"
  fi
else
  warn "MANAGE_NGINX=0 — add nginx vhosts yourself (see Scripts/config/nexoclinic.conf.template)"
  warn "  App proxy → http://127.0.0.1:${APP_PORT}"
fi

if [[ ! -f /etc/systemd/system/nexoclinic-backup.timer ]]; then
  warn "There is no daily backup yet. Turn it on once: sudo bash $SCRIPT_DIR/backup.sh --schedule"
fi
log "Deploy finished."
log "Verify:"
log "  curl http://127.0.0.1:${APP_PORT}/health"
log "  curl -I http://${DOMAIN}/"
