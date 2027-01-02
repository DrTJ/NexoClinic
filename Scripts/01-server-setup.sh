#!/usr/bin/env bash
# One-time Fedora server preparation for Nexo Clinic.
# Run on the server as root:
#   sudo bash Scripts/01-server-setup.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root

# Only install Nexo Clinic dependencies — never run a full OS upgrade here.
ensure_base_packages
ensure_docker
ensure_docker_network
systemctl enable --now nginx firewalld

log "Creating deploy user and directories"
if ! id "$DEPLOY_USER" &>/dev/null; then
  useradd -m -s /bin/bash "$DEPLOY_USER"
fi
usermod -aG docker "$DEPLOY_USER"

mkdir -p "$APP_ROOT"
chown -R "$DEPLOY_USER:$DEPLOY_USER" "$APP_ROOT"
chmod 755 "$APP_ROOT"
ensure_env_file

log "Opening firewall ports (HTTP/HTTPS; the database stays local-only)"
firewall-cmd --permanent --add-service=http
firewall-cmd --permanent --add-service=https
firewall-cmd --reload

log "Server setup complete."
log "Next steps:"
log "  1) Check $ENV_FILE (email settings, time zone)"
log "  2) Point DNS for ${APP_HOSTS[*]} to this server"
log "  3) Run Scripts/deploy-on-server.sh (or deploy-from-local.sh from your machine)"
