#!/usr/bin/env bash
# A simple load test: how many visitors a copy of the site can serve, and how slow it gets.
# It only loads the sign-in page. It signs nobody in and changes nothing.
#
#   Scripts/load-test.sh https://test.example.com
#   Scripts/load-test.sh https://test.example.com --seconds 30 --visitors 50
#
# Run it against a test copy. Against the live site it slows real clinics down for as long as it runs, so the script
# always asks first.
#
#   --seconds N    how long each page is tested (default 20)
#   --visitors N   how many visitors ask at the same time (default 20)
#
# What to read in the result: "Req/Sec" is how many pages a second the server delivered, "Latency" how long a
# visitor waited (the 97.5% column is what the slowest visitors saw), and any "errors", "timeouts" or "non 2xx"
# means the server started refusing or failing. Needs Node.js; the tool (autocannon) is fetched on first use.
set -euo pipefail

SITE=""; SECONDS_EACH=20; VISITORS=20
while [[ $# -gt 0 ]]; do
  case "$1" in
    --seconds) SECONDS_EACH="${2:?}"; shift 2 ;;
    --visitors) VISITORS="${2:?}"; shift 2 ;;
    -h|--help) sed -n '2,/^set -euo/p' "$0" | sed '$d; s/^# \{0,1\}//'; exit 0 ;;
    -*) echo "Unknown option: $1" >&2; exit 2 ;;
    *) SITE="$1"; shift ;;
  esac
done
[[ -n "$SITE" ]] || { echo "Give the site's address, for example: Scripts/load-test.sh https://test.example.com" >&2; exit 2; }
SITE="${SITE%/}"
command -v npx >/dev/null || { echo "Node.js is needed (npx was not found)." >&2; exit 2; }

if [[ "${LOAD_TEST_YES:-}" != "yes" ]]; then
  read -r -p "Is this a test copy? On the live site, real clinics will be slowed down. Type yes to go on: " answer
  [[ "$answer" == "yes" ]] || { echo "Stopped."; exit 1; }
fi

run() {
  local name="$1" url="$2"
  echo
  echo "==== $name: $url  ($VISITORS visitors at once, $SECONDS_EACH seconds)"
  npx --yes autocannon@7 --connections "$VISITORS" --duration "$SECONDS_EACH" --latency --no-progress "$url"
}

run "Sign-in page" "$SITE/Account/Login"
run "Health check (with the database)" "$SITE/health"

echo
echo "Done."
