#!/usr/bin/env bash
# Runs the checks on this computer. Run it before merging into main, or before a release. It stops nothing by itself;
# it tells you.
#
#   Scripts/check-before-merge.sh                   the scripts and the tests, in memory
#   Scripts/check-before-merge.sh --with-database   the tests on a throwaway PostgreSQL 16 too (needs Docker)
#
# Needs: the .NET 9 SDK. With only a newer SDK, set DOTNET_ROLL_FORWARD=Major.
# To use a PostgreSQL you already have, set CLINIC_TEST_POSTGRES="Host=...;Username=...;Password=...". The tests create
# and drop databases there whose names start with clinic_test_. Never point it at the live server.
set -uo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$REPO_ROOT" || exit 2

with_database=0
for arg in "$@"; do
  case "$arg" in
    --with-database) with_database=1 ;;
    -h|--help) sed -n '2,/^set -uo/p' "$0" | sed '$d; s/^# \{0,1\}//'; exit 0 ;;
    *) echo "Unknown option: $arg" >&2; exit 2 ;;
  esac
done

results=(); failed=0
step() {
  local name="$1" started=$SECONDS; shift
  echo; echo "==== $name"
  if "$@"; then results+=("passed  $name  ($((SECONDS - started))s)"); else results+=("FAILED  $name  ($((SECONDS - started))s)"); failed=1; fi
}

check_scripts() { local f; for f in Scripts/*.sh; do bash -n "$f" || return 1; done; }
tests() { dotnet test RoyaClinic.Website.RegressionTests --nologo; }
tests_in_memory() { CLINIC_TEST_POSTGRES='' tests; }
tests_on_postgres() {
  if [[ -n "${CLINIC_TEST_POSTGRES:-}" ]]; then tests; return; fi
  local name="nexoclinic-check-$$" code=1 port
  docker run -d --rm --name "$name" -e POSTGRES_PASSWORD=check -p 127.0.0.1::5432 postgres:16-alpine >/dev/null || return 1
  port="$(docker port "$name" 5432 | head -1 | sed 's/.*://')"
  for _ in $(seq 1 60); do docker exec "$name" pg_isready -h 127.0.0.1 -U postgres >/dev/null 2>&1 && break; sleep 1; done
  CLINIC_TEST_POSTGRES="Host=127.0.0.1;Port=$port;Username=postgres;Password=check" tests && code=0
  docker rm -f "$name" >/dev/null 2>&1
  return "$code"
}

step "Scripts" check_scripts
step "Tests in memory" tests_in_memory
if [[ "$with_database" == 1 ]]; then step "Tests on PostgreSQL" tests_on_postgres; fi

echo
branch="$(git rev-parse --abbrev-ref HEAD 2>/dev/null || echo "no git")"
dirty="$(git status --porcelain 2>/dev/null | head -1)"
echo "==== Summary ($branch at $(git rev-parse --short HEAD 2>/dev/null || echo "?")${dirty:+, with uncommitted changes})"
printf '  %s\n' "${results[@]}"
if [[ "$failed" == 1 ]]; then echo "Something failed: do not merge until it is fixed or understood."; exit 1; fi
echo "Everything that ran passed."
