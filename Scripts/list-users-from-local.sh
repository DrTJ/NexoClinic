#!/usr/bin/env bash
# Run the server-side user listing over SSH from your local machine.
# Does NOT use the web API — only SSH + docker exec + psql on the host.
#
# Prerequisites:
#   - Scripts/config/deploy.env with REMOTE_HOST set
#   - Scripts/list-users.sh already on the server (deployed with the app under APP_ROOT/Scripts)
#
# Usage:
#   bash Scripts/list-users-from-local.sh
#   bash Scripts/list-users-from-local.sh --password 'ssh-secret'
#   bash Scripts/list-users-from-local.sh --sync   # rsync Scripts/ first, then list
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"

SYNC_SCRIPTS=0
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
    --sync) SYNC_SCRIPTS=1 ;;
    *) die "Unknown option: $1 (supported: --password, --sync)" ;;
  esac
  shift
done

[[ -n "$REMOTE_HOST" ]] || die "Set REMOTE_HOST in $DEPLOY_ENV"
require_command ssh

if [[ -n "${REMOTE_PASSWORD:-}" ]] && ! command -v sshpass >/dev/null 2>&1; then
  warn "--password given but 'sshpass' is not installed — ssh will still prompt."
fi

trap close_remote_session EXIT
open_remote_session

if [[ "$SYNC_SCRIPTS" -eq 1 ]]; then
  require_command rsync
  log "Syncing Scripts/ to ${REMOTE}:${APP_ROOT}/Scripts/"
  remote_ssh "mkdir -p '$APP_ROOT/Scripts'"
  rsync -avz -e "$RSYNC_SSH_CMD" \
    "$SCRIPT_DIR/" "${REMOTE}:${APP_ROOT}/Scripts/"
fi

REMOTE_SCRIPT="${APP_ROOT}/Scripts/list-users.sh"
log "Running ${REMOTE_SCRIPT} on ${REMOTE}"
remote_ssh "sudo bash $(printf '%q' "$REMOTE_SCRIPT")"
