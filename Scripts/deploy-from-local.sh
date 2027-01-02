#!/usr/bin/env bash
# Publish the website from your computer to the server, in one command.
#
# Prerequisites:
#   - SSH access to the server (key-based auth recommended)
#   - Scripts/config/deploy.env with REMOTE_HOST set
#   - Server already bootstrapped with 01-server-setup.sh (or pass --setup)
#
# Usage:
#   bash Scripts/deploy-from-local.sh [--password PASS] [--db-password DBPASS] \
#        [--tls] [--skip-db] [--setup] [--configure-nginx] [--prune-cache] \
#        [--delay-run MINUTES]
#
#   --password     SSH login password for the remote server (quote it if it has
#                  special chars; requires sshpass on this machine to avoid prompting)
#   --db-password  PostgreSQL password used on the server (overrides PG_PASSWORD
#                  from deploy.env)
#   --skip-db      App only (does not touch Postgres or nginx — safe for HTTPS)
#   --tls          Re-render nginx and (re)apply Let's Encrypt certificates
#   --configure-nginx   Re-render nginx HTTP vhosts only (avoid on servers that already have TLS)
#   --setup        Run 01-server-setup.sh on the server before deploying
#   --prune-cache  Clear the Docker build cache before building (reclaims disk on
#                  small servers where cache growth can fill the disk). Off by default.
#   --delay-run    Sleep MINUTES first, then start the deploy (e.g. --delay-run 15).
#                  The wait is idle only — no rsync, SSH, Docker build, or
#                  dotnet publish until it finishes.
#
# SSH password auth opens one multiplexed session (reused for all rsync/ssh steps).
# Prefer: --password '...'  (or REMOTE_PASSWORD in deploy.env). Falls back to one interactive prompt.

# Handle --delay-run before sourcing helpers or any deploy work so compilation
# cannot start during the wait. After sleeping, re-exec without this flag.
DELAY_RUN_MINUTES=0
_DEPLOY_ARGS=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    --delay-run|--delay-run=*)
      if [[ "$1" == --delay-run=* ]]; then
        DELAY_RUN_MINUTES="${1#--delay-run=}"
      else
        if [[ $# -lt 2 ]]; then
          echo "ERROR: --delay-run requires a value (minutes)" >&2
          exit 1
        fi
        DELAY_RUN_MINUTES="$2"
        shift
      fi
      if [[ ! "$DELAY_RUN_MINUTES" =~ ^[0-9]+$ ]]; then
        echo "ERROR: --delay-run must be a non-negative integer (minutes)" >&2
        exit 1
      fi
      ;;
    *) _DEPLOY_ARGS+=("$1") ;;
  esac
  shift
done

if [[ "$DELAY_RUN_MINUTES" -gt 0 ]]; then
  printf '\033[1;34m==>\033[0m Waiting %s minute(s) before starting deploy (idle — no compile)...\n' "$DELAY_RUN_MINUTES"
  sleep $((DELAY_RUN_MINUTES * 60))
  printf '\033[1;34m==>\033[0m Delay finished — starting deploy\n'
  _SELF="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/$(basename "${BASH_SOURCE[0]}")"
  exec bash "$_SELF" "${_DEPLOY_ARGS[@]}"
fi
set -- "${_DEPLOY_ARGS[@]}"
unset DELAY_RUN_MINUTES _DEPLOY_ARGS

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"

ENABLE_TLS=0
SKIP_DB=0
RUN_SETUP=0
CONFIGURE_NGINX=0
PRUNE_CACHE=0
while [[ $# -gt 0 ]]; do
  case "$1" in
    --password|--password=*)
      if [[ "$1" == --password=* ]]; then
        REMOTE_PASSWORD="${1#--password=}"
      else
        [[ $# -ge 2 ]] || die "--password requires a value"
        REMOTE_PASSWORD="$2"
        shift
      fi
      export REMOTE_PASSWORD
      ;;
    --db-password|--db-password=*)
      if [[ "$1" == --db-password=* ]]; then
        PG_PASSWORD="${1#--db-password=}"
      else
        [[ $# -ge 2 ]] || die "--db-password requires a value"
        PG_PASSWORD="$2"
        shift
      fi
      export PG_PASSWORD
      ;;
    --tls)              ENABLE_TLS=1; CONFIGURE_NGINX=1 ;;
    --skip-db)          SKIP_DB=1 ;;
    --setup)            RUN_SETUP=1 ;;
    --configure-nginx)  CONFIGURE_NGINX=1 ;;
    --prune-cache)      PRUNE_CACHE=1 ;;
    *) die "Unknown option: $1" ;;
  esac
  shift
done

[[ -n "$REMOTE_HOST" ]] || die "Set REMOTE_HOST in $DEPLOY_ENV"

require_command rsync ssh

# A supplied SSH password only avoids the interactive prompt when sshpass exists.
if [[ -n "${REMOTE_PASSWORD:-}" ]] && ! command -v sshpass >/dev/null 2>&1; then
  warn "--password given but 'sshpass' is not installed — ssh will still prompt."
  warn "  Install it (macOS: brew install sshpass) or use key-based auth."
fi

trap close_remote_session EXIT
open_remote_session

log "Syncing project to ${REMOTE}:${APP_ROOT}"
remote_ssh "mkdir -p '$APP_ROOT'"

# Sync only what production needs (exclude build artifacts).
rsync -avz --delete \
  -e "$RSYNC_SSH_CMD" \
  --exclude '.git/' \
  --exclude 'bin/' \
  --exclude 'obj/' \
  --exclude '.DS_Store' \
  --exclude 'App_Data/' \
  --exclude 'DAL/Scripts/' \
  "$REPO_ROOT/DAL" "$REPO_ROOT/Website" \
  "$REPO_ROOT/Dockerfile" "$REPO_ROOT/.dockerignore" \
  "${REMOTE}:${APP_ROOT}/"

rsync -avz \
  -e "$RSYNC_SSH_CMD" \
  --exclude 'config/*.env' \
  "$SCRIPT_DIR/" "${REMOTE}:${APP_ROOT}/Scripts/"

# The settings hold the database password, so only the owner can read them on the server, and they travel through the
# encrypted connection instead of a command line that other users of the server can see. The SSH password stays here.
{
  if [[ -f "$DEPLOY_ENV" ]]; then grep -vE '^[[:space:]]*(export[[:space:]]+)?REMOTE_PASSWORD=' "$DEPLOY_ENV" || true; fi
  if [[ -n "$PG_PASSWORD" ]]; then printf '\nPG_PASSWORD=%q\n' "$PG_PASSWORD"; fi
} | remote_ssh "umask 077 && mkdir -p '$APP_ROOT/Scripts/config' && cat > '$APP_ROOT/Scripts/config/deploy.env.new' && mv '$APP_ROOT/Scripts/config/deploy.env.new' '$APP_ROOT/Scripts/config/deploy.env'"

DEPLOY_ARGS=()
[[ "$SKIP_DB" -eq 1 ]] && DEPLOY_ARGS+=(--skip-db)
if [[ "$CONFIGURE_NGINX" -eq 1 ]]; then
  [[ "$ENABLE_TLS" -eq 1 ]] && DEPLOY_ARGS+=(--tls)
  [[ "$ENABLE_TLS" -eq 0 ]] && DEPLOY_ARGS+=(--configure-nginx)
elif [[ "$SKIP_DB" -eq 1 ]]; then
  DEPLOY_ARGS+=(--skip-nginx)
fi

[[ "$PRUNE_CACHE" -eq 1 ]] && DEPLOY_ARGS+=(--prune-cache)

REMOTE_DEPLOY="sudo bash '${APP_ROOT}/Scripts/deploy-on-server.sh' ${DEPLOY_ARGS[*]:-}"

REMOTE_SCRIPT=""
if [[ "$RUN_SETUP" -eq 1 ]]; then
  log "Running remote server setup + deploy (single SSH session)"
  REMOTE_SCRIPT="sudo bash '${APP_ROOT}/Scripts/01-server-setup.sh' && ${REMOTE_DEPLOY}"
else
  log "Running remote deploy"
  REMOTE_SCRIPT="$REMOTE_DEPLOY"
fi

remote_ssh "$REMOTE_SCRIPT"

log "Website published → https://${DOMAIN}/"
