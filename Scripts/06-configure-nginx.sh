#!/usr/bin/env bash
# Render and install the Nginx site config; optionally obtain TLS certificates.
#
# Usage:
#   sudo bash Scripts/06-configure-nginx.sh              # HTTP only
#   sudo bash Scripts/06-configure-nginx.sh --tls       # HTTP + Let's Encrypt
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root
require_command nginx

ENABLE_TLS=0
[[ "${1:-}" == "--tls" ]] && ENABLE_TLS=1

# Space-separated server_name list (apex + optional www) and matching certbot -d flags.
APP_HOSTS_CSV="${APP_HOSTS[*]}"
CERTBOT_DOMAINS=()
for host in "${APP_HOSTS[@]}"; do
  CERTBOT_DOMAINS+=(-d "$host")
done
TEMPLATE="$SCRIPT_DIR/config/nexoclinic.conf.template"
[[ -f "$TEMPLATE" ]] || die "Missing template: $TEMPLATE"

log "Writing Nginx config to $NGINX_CONF"
sed \
  -e "s|__APP_HOSTS__|${APP_HOSTS_CSV}|g" \
  -e "s|__APP_PORT__|${APP_PORT}|g" \
  "$TEMPLATE" > "$NGINX_CONF"

nginx -t
systemctl reload nginx

# If Let's Encrypt certs already exist, re-apply them after rewriting the HTTP
# template — otherwise a redeploy without --tls would drop the :443 blocks.
certbot_has_cert() {
  local host="${1//./\\.}" certificates
  certificates="$(certbot certificates 2>/dev/null || true)"
  grep -Eq "^[[:space:]]*Domains:.*[[:space:]]${host}([[:space:]]|\$)" <<< "$certificates"
}

if [[ "$ENABLE_TLS" -eq 1 ]]; then
  require_command certbot
  log "Requesting Let's Encrypt certificates for: ${APP_HOSTS[*]}"
  certbot --nginx --non-interactive --agree-tos --redirect \
    -m "$CERTBOT_EMAIL" \
    "${CERTBOT_DOMAINS[@]}"
  systemctl reload nginx
  log "TLS enabled. Certbot renew timer: systemctl list-timers | grep certbot"
elif certbot_has_cert "$DOMAIN"; then
  require_command certbot
  log "Existing certificates detected — re-applying TLS to the new nginx config"
  certbot --nginx --non-interactive --agree-tos --redirect --keep-until-expiring \
    -m "$CERTBOT_EMAIL" \
    "${CERTBOT_DOMAINS[@]}"
  systemctl reload nginx
  log "TLS preserved."
else
  warn "Running HTTP only. Re-run with --tls after DNS propagates:"
  warn "  sudo bash Scripts/06-configure-nginx.sh --tls"
fi

log "Nginx configured."
log "  Site: http://${DOMAIN}/"
