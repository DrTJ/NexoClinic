#!/usr/bin/env bash
# Quick update: rebuild and restart the app (nginx stays as it is).
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root
bash "$SCRIPT_DIR/04-deploy-app.sh"
log "Update complete."
