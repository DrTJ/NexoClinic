#!/usr/bin/env bash
# Creates the tables in an empty database, or checks that an existing one fits this version of the app.
# 04-deploy-app.sh does this on every deploy; run it by hand only to check. The app image must exist.
#
#   sudo bash Scripts/03-setup-database.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$SCRIPT_DIR/common.sh"
require_root

docker image inspect "$APP_IMAGE" >/dev/null 2>&1 || die "There is no image $APP_IMAGE yet. Run Scripts/deploy-on-server.sh first."
run_app_once prepare-database
