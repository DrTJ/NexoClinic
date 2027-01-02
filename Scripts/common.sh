#!/usr/bin/env bash
# Shared configuration and helpers for Nexo Clinic deployment scripts.
# Source this file — do not execute directly.
set -euo pipefail

# Repo root (parent of Scripts/).
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

# Load deploy overrides (create from config/deploy.env.example).
DEPLOY_ENV="${DEPLOY_ENV:-$SCRIPT_DIR/config/deploy.env}"
if [[ -f "$DEPLOY_ENV" ]]; then
  # shellcheck disable=SC1090
  source "$DEPLOY_ENV"
fi

# --- Defaults (override in config/deploy.env) ---
DOMAIN="${DOMAIN:-nexoclinic.example}"
# Use the ${VAR-default} form (no colon) so an explicit blank WEB_SUBDOMAIN=
# in deploy.env is respected (serves only $DOMAIN) instead of falling back to www.
WEB_SUBDOMAIN="${WEB_SUBDOMAIN-www}"

DEPLOY_USER="${DEPLOY_USER:-nexoclinic}"
APP_ROOT="${APP_ROOT:-/opt/nexoclinic}"
ENV_FILE="${ENV_FILE:-/etc/nexoclinic/env}"
NGINX_CONF="${NGINX_CONF:-/etc/nginx/conf.d/nexoclinic.conf}"

# The app serves the apex domain plus an optional extra subdomain (e.g. www).
# Leave WEB_SUBDOMAIN blank in deploy.env to serve/certify only $DOMAIN.
APP_HOSTS=("${DOMAIN}")
[[ -n "${WEB_SUBDOMAIN}" ]] && APP_HOSTS+=("${WEB_SUBDOMAIN}.${DOMAIN}")

# Space-separated additional hostnames (full FQDNs) for server_name + certbot.
# Use for extra subdomains (api./admin.) or a second brand's apex/www.
EXTRA_HOSTS="${EXTRA_HOSTS:-}"
if [[ -n "${EXTRA_HOSTS}" ]]; then
  # shellcheck disable=SC2206
  EXTRA_HOSTS_ARR=(${EXTRA_HOSTS})
  APP_HOSTS+=("${EXTRA_HOSTS_ARR[@]}")
fi

# The website: pages, the API and the reminder job, in one container.
APP_IMAGE="${APP_IMAGE:-nexoclinic-web:latest}"
APP_CONTAINER="${APP_CONTAINER:-nexoclinic-web}"
# Host port (localhost only). Different from TuTurno (18081, 18082) and Amiguito (18080), so they can share a server.
APP_PORT="${APP_PORT:-18083}"
# Container internal port (matches Dockerfile ASPNETCORE_HTTP_PORTS).
APP_CONTAINER_PORT="${APP_CONTAINER_PORT:-8080}"
# Named volume for patient files, encryption keys and the chosen database. Must survive every deploy.
APP_DATA_VOLUME="${APP_DATA_VOLUME:-nexoclinic-data}"
# Backups on the server, and how many are kept of each kind.
BACKUP_DIR="${BACKUP_DIR:-/var/backups/nexoclinic}"
BACKUP_KEEP="${BACKUP_KEEP:-14}"
BACKUP_PASSWORD_FILE="${BACKUP_PASSWORD_FILE:-/etc/nexoclinic/backup.password}"

# Each container's log is capped, so a noisy day cannot fill the disk: 5 files of 20 MB each by default.
LOG_MAX_SIZE="${LOG_MAX_SIZE:-20m}"
LOG_MAX_FILES="${LOG_MAX_FILES:-5}"

# PostgreSQL (Docker on the same host, localhost only).
PG_CONTAINER="${PG_CONTAINER:-nexoclinic-postgres}"
PG_IMAGE="${PG_IMAGE:-postgres:16-alpine}"
# Host port (localhost only). TuTurno uses 55433 and Amiguito 55432.
PG_PORT="${PG_PORT:-55434}"
PG_DB="${PG_DB:-nexoclinic}"
PG_USER="${PG_USER:-nexoclinic}"
PG_DATA_VOLUME="${PG_DATA_VOLUME:-nexoclinic-pg-data}"
# Database password (single source of truth; synced into the app env file).
PG_PASSWORD="${PG_PASSWORD:-${DB_PASSWORD:-}}"

# Shared Docker network so the app container can reach Postgres by container name.
DOCKER_NETWORK="${DOCKER_NETWORK:-nexoclinic-net}"

# Set to 0 if you already manage nginx vhosts yourself (skips 06-configure-nginx.sh).
MANAGE_NGINX="${MANAGE_NGINX:-1}"

REMOTE_HOST="${REMOTE_HOST:-}"
REMOTE_USER="${REMOTE_USER:-root}"
REMOTE_PORT="${REMOTE_PORT:-22}"
SSH_OPTS="${SSH_OPTS:--o StrictHostKeyChecking=accept-new}"
CERTBOT_EMAIL="${CERTBOT_EMAIL:-admin@${DOMAIN}}"

log()  { printf '\033[1;34m==>\033[0m %s\n' "$*"; }
warn() { printf '\033[1;33m!!>\033[0m %s\n' "$*"; }
die()  { printf '\033[1;31mERROR:\033[0m %s\n' "$*" >&2; exit 1; }

require_root() {
  [[ "${EUID:-$(id -u)}" -eq 0 ]] || die "Run as root (sudo)."
}

require_command() {
  local cmd
  for cmd in "$@"; do
    command -v "$cmd" >/dev/null 2>&1 || die "Missing required command: $cmd"
  done
}

ensure_env_file() {
  [[ -f "$ENV_FILE" ]] && return 0
  require_command openssl
  mkdir -p "$(dirname "$ENV_FILE")"
  (umask 077; sed "s|^Jwt__Key=.*|Jwt__Key=$(openssl rand -hex 48)|" "$SCRIPT_DIR/config/env.example" > "$ENV_FILE")
  log "Created $ENV_FILE with a new signing key for this server"
}

ensure_base_packages() {
  require_root
  if command -v dnf >/dev/null 2>&1; then
    dnf -y install \
      curl git rsync tar unzip \
      firewalld nginx certbot python3-certbot-nginx
  else
    die "Unsupported package manager — this deploy expects Fedora with dnf."
  fi
}

ensure_docker() {
  require_root
  if command -v docker >/dev/null 2>&1; then
    systemctl enable --now docker
    return 0
  fi

  log "Installing Docker CE"
  dnf -y install dnf-plugins-core
  if ! dnf config-manager addrepo --from-repofile=https://download.docker.com/linux/fedora/docker-ce.repo 2>/dev/null; then
    dnf config-manager --add-repo https://download.docker.com/linux/fedora/docker-ce.repo
  fi
  dnf -y install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
  systemctl enable --now docker
}

ensure_docker_network() {
  docker network inspect "$DOCKER_NETWORK" >/dev/null 2>&1 && return 0
  log "Creating docker network '$DOCKER_NETWORK'"
  docker network create "$DOCKER_NETWORK" >/dev/null
}

# --- Disk space guardrails ---------------------------------------------------
# Deploys build the image on the host, so Docker build cache + images can grow to
# many GB and fill the OS disk. When that happens Postgres can no longer write its
# lock file and crash-loops, the app can't reach it and crash-loops too, and nginx
# serves a site-wide 502. These helpers reclaim space automatically when the disk
# gets tight so a deploy never fills the disk and takes the site down.
DISK_WARN_PERCENT="${DISK_WARN_PERCENT:-85}"
DISK_CRIT_PERCENT="${DISK_CRIT_PERCENT:-95}"
# Keep recent build cache for fast rebuilds; drop anything older than this.
BUILD_CACHE_MAX_AGE="${BUILD_CACHE_MAX_AGE:-168h}"

# Percent used (integer, no % sign) of the filesystem backing the given path.
disk_usage_percent() {
  df -P "${1:-/}" 2>/dev/null | awk 'NR==2 { gsub(/%/, "", $5); print $5 }'
}

# Directory where Docker stores images/build cache/volumes. Honours a custom
# data-root set in /etc/docker/daemon.json (e.g. when moved to an attached volume).
docker_root_dir() {
  docker info --format '{{.DockerRootDir}}' 2>/dev/null || echo /var/lib/docker
}

# Reclaim Docker disk space when the filesystem backing its data-root is getting
# full. Called before a build so a nearly-full disk is cleared up front instead of
# failing halfway through (which is what took the site down). Aborts if still
# critically full after pruning, so we never start a doomed build.
guard_disk_space() {
  local root used mount
  root="$(docker_root_dir)"
  used="$(disk_usage_percent "$root")"
  [[ -n "$used" ]] || { warn "Could not read disk usage for $root — skipping disk guard"; return 0; }

  mount="$(df -P "$root" 2>/dev/null | awk 'NR==2 { print $6 }')"
  log "Disk usage on ${mount:-/} (Docker root: $root) is ${used}%"

  if (( used >= DISK_WARN_PERCENT )); then
    warn "Disk at ${used}% (>= ${DISK_WARN_PERCENT}%) — reclaiming Docker build cache and dangling images"
    docker builder prune -af >/dev/null 2>&1 || true
    docker image prune -f >/dev/null 2>&1 || true
    used="$(disk_usage_percent "$root")"
    log "Disk usage after prune: ${used}%"
  fi

  if (( used >= DISK_CRIT_PERCENT )); then
    die "Disk still at ${used}% after pruning (>= ${DISK_CRIT_PERCENT}%). Free space or attach a larger volume before deploying — building now would fill the disk and crash-loop Postgres + the app (nginx 502)."
  fi
}

# Small VPS hosts often OOM (Docker exit 137) while compiling Nexo Clinic. Ensure
# at least 2 GB of swap before image builds so dotnet publish can finish.
BUILD_SWAP_MB="${BUILD_SWAP_MB:-2048}"
BUILD_SWAP_MIN_KB="${BUILD_SWAP_MIN_KB:-1048576}"
BUILD_SWAP_FILE="${BUILD_SWAP_FILE:-/var/swap/nexoclinic-build.swap}"

ensure_build_swap() {
  local total_kb
  total_kb="$(awk '/^SwapTotal:/ {print $2}' /proc/meminfo 2>/dev/null || echo 0)"
  if (( total_kb >= BUILD_SWAP_MIN_KB )); then
    return 0
  fi

  if [[ ! -f "$BUILD_SWAP_FILE" ]]; then
    log "Swap is low (${total_kb}KB) — creating ${BUILD_SWAP_MB}MB file at $BUILD_SWAP_FILE for Docker builds"
    mkdir -p "$(dirname "$BUILD_SWAP_FILE")"
    if ! fallocate -l "${BUILD_SWAP_MB}M" "$BUILD_SWAP_FILE" 2>/dev/null; then
      dd if=/dev/zero of="$BUILD_SWAP_FILE" bs=1M count="$BUILD_SWAP_MB" status=none
    fi
    chmod 600 "$BUILD_SWAP_FILE"
    mkswap "$BUILD_SWAP_FILE" >/dev/null
    if ! grep -qF "$BUILD_SWAP_FILE" /etc/fstab 2>/dev/null; then
      printf '%s none swap sw 0 0\n' "$BUILD_SWAP_FILE" >> /etc/fstab
    fi
  fi

  if ! swapon --show | grep -qF "$BUILD_SWAP_FILE"; then
    swapon "$BUILD_SWAP_FILE"
    log "Enabled swap $(awk '/^SwapTotal:/ {print $2}' /proc/meminfo)KB"
  fi
}

# Cap build-cache growth without slowing normal deploys: drop cache older than
# BUILD_CACHE_MAX_AGE while keeping recent layers for fast rebuilds. Best-effort.
trim_build_cache() {
  docker builder prune -f --filter "until=${BUILD_CACHE_MAX_AGE}" >/dev/null 2>&1 || true
}

ensure_server_prerequisites() {
  require_root
  local missing=0
  for cmd in dnf nginx docker; do
    command -v "$cmd" >/dev/null 2>&1 || missing=1
  done
  if [[ "$missing" -eq 1 ]]; then
    log "Installing missing server prerequisites (nginx, docker, …)"
    ensure_base_packages
    ensure_docker
  fi
  systemctl enable --now docker nginx firewalld 2>/dev/null || true
  mkdir -p "$APP_ROOT" "$(dirname "$ENV_FILE")"
  ensure_env_file
}

# --- Remote SSH session (password entered once for deploy-from-local.sh) ---
REMOTE="${REMOTE_USER}@${REMOTE_HOST}"
# macOS TMPDIR paths are too long for Unix sockets (~104 byte limit); keep this short.
SSH_CONTROL_DIR="${SSH_CONTROL_DIR:-${HOME}/.ssh/nexoclinic-cm}"
SSH_CONTROL_PATH="${SSH_CONTROL_PATH:-${SSH_CONTROL_DIR}/%C}"

# Built after deploy.env is loaded; call init_remote_ssh after REMOTE_HOST is known.
SSH_MUX_OPTS=()
RSYNC_SSH_CMD=""

init_remote_ssh() {
  [[ -n "$REMOTE_HOST" ]] || return 0

  mkdir -p "$SSH_CONTROL_DIR"
  chmod 700 "$SSH_CONTROL_DIR" 2>/dev/null || true
  SSH_MUX_OPTS=(
    -p "$REMOTE_PORT"
    $SSH_OPTS
    -o ControlMaster=auto
    -o ControlPath="$SSH_CONTROL_PATH"
    -o ControlPersist=10m
  )
  RSYNC_SSH_CMD="ssh -p $REMOTE_PORT $SSH_OPTS -o ControlMaster=auto -o ControlPath=$SSH_CONTROL_PATH -o ControlPersist=10m"
}

remote_uses_key_auth() {
  ssh "${SSH_MUX_OPTS[@]}" -o BatchMode=yes -o ConnectTimeout=8 "$REMOTE" true 2>/dev/null
}

prompt_remote_password_once() {
  [[ -n "$REMOTE_HOST" ]] || return 0
  remote_uses_key_auth && return 0
  [[ -n "${REMOTE_PASSWORD:-}" ]] && return 0

  read -rsp "SSH password for ${REMOTE}: " REMOTE_PASSWORD
  echo
}

open_remote_session() {
  [[ -n "$REMOTE_HOST" ]] || return 0
  init_remote_ssh

  if ssh "${SSH_MUX_OPTS[@]}" -O check "$REMOTE" 2>/dev/null; then
    log "Reusing open SSH session to ${REMOTE}"
    return 0
  fi

  if remote_uses_key_auth; then
    log "Opening SSH session to ${REMOTE} (key auth)"
  else
    prompt_remote_password_once
    log "Opening SSH session to ${REMOTE} (enter password once)"
  fi

  if [[ -n "${REMOTE_PASSWORD:-}" ]] && command -v sshpass >/dev/null 2>&1; then
    SSHPASS="$REMOTE_PASSWORD" sshpass -e \
      ssh "${SSH_MUX_OPTS[@]}" -o ControlMaster=yes -MNf "$REMOTE"
  else
    ssh "${SSH_MUX_OPTS[@]}" -o ControlMaster=yes -MNf "$REMOTE"
  fi
}

close_remote_session() {
  [[ -n "$REMOTE_HOST" ]] || return 0
  init_remote_ssh
  ssh "${SSH_MUX_OPTS[@]}" -O exit "$REMOTE" 2>/dev/null || true
}

remote_ssh() {
  if [[ -n "${REMOTE_PASSWORD:-}" ]] && command -v sshpass >/dev/null 2>&1; then
    SSHPASS="$REMOTE_PASSWORD" sshpass -e ssh "${SSH_MUX_OPTS[@]}" "$REMOTE" "$@"
  else
    ssh "${SSH_MUX_OPTS[@]}" "$REMOTE" "$@"
  fi
}

prompt_db_password_once() {
  [[ -n "$PG_PASSWORD" ]] && return 0
  read -rsp "PostgreSQL password for user '${PG_USER}': " PG_PASSWORD
  echo
  export PG_PASSWORD
}

# Keep the app's settings file in step with the database password from deploy.env (single source of truth).
sync_db_password_to_env_file() {
  [[ -n "$PG_PASSWORD" ]] || return 0
  # These would end or change the connection string.
  [[ "$PG_PASSWORD" =~ ^[A-Za-z0-9._~!@#%^*+=:-]+$ ]] \
    || die "PG_PASSWORD may only hold letters, digits and . _ ~ ! @ # % ^ * + = : -   (try: openssl rand -hex 24)"
  [[ "$PG_PASSWORD" != ChangeMe* ]] || die "PG_PASSWORD in deploy.env is still the example. Make one with: openssl rand -hex 24"
  ensure_env_file

  # The app runs in a container and reaches PostgreSQL by container name over the shared network.
  local tmp="${ENV_FILE}.tmp.$$"
  (
    umask 077
    grep -v -e '^ConnectionStrings__DefaultConnection=' -e '^Database__Provider=' "$ENV_FILE" > "$tmp" || true
    printf 'Database__Provider=PostgreSql\nConnectionStrings__DefaultConnection=Host=%s;Port=5432;Database=%s;Username=%s;Password=%s\n' \
      "$PG_CONTAINER" "$PG_DB" "$PG_USER" "$PG_PASSWORD" >> "$tmp"
  )
  mv "$tmp" "$ENV_FILE"
  log "Synced the database password into $ENV_FILE"
}

# Starts a one-time container of the app, with its settings and files, for example for prepare-database.
run_app_once() {
  docker run --rm --network "$DOCKER_NETWORK" --env-file "$ENV_FILE" \
    -v "${APP_DATA_VOLUME}:/app/App_Data" "$APP_IMAGE" "$@"
}

# docker inspect matches images as well as containers. The app image is named
# nexoclinic-web:latest, so inspect nexoclinic-web succeeds even when the
# container has never been created. Always ask for a container by name.
container_exists() {
  docker container inspect "$1" >/dev/null 2>&1
}

container_running() {
  [[ "$(docker container inspect --format '{{.State.Running}}' "$1" 2>/dev/null)" == true ]]
}

port_listening() {
  local port="$1"
  ss -tlnH "sport = :${port}" 2>/dev/null | grep -q .
}

port_listener_detail() {
  local port="$1"
  ss -tlnpH "sport = :${port}" 2>/dev/null | head -1 || echo "(unknown process)"
}

# Fail if another service already owns a localhost port Nexo Clinic needs.
ensure_port_available() {
  local port="$1"
  local label="$2"
  local allowed_container="${3:-}"

  port_listening "$port" || return 0

  if [[ -n "$allowed_container" ]] && container_running "$allowed_container"; then
    local mapped
    mapped=$(docker port "$allowed_container" 2>/dev/null | grep -o "${port}[^[:space:]]*" | head -1 || true)
    [[ -n "$mapped" ]] && return 0
  fi

  die "Port ${port} (${label}) is already in use by another service: $(port_listener_detail "$port"). Change the port in Scripts/config/deploy.env (APP_PORT / PG_PORT) or stop the conflicting service."
}

show_port_plan() {
  log "Nexo Clinic port plan (localhost only, so it does not disturb other sites on 80/443):"
  log "  App  → 127.0.0.1:${APP_PORT} (nginx passes ${DOMAIN}:443 to it)"
  log "  DB   → 127.0.0.1:${PG_PORT} (PostgreSQL in Docker, not public)"
  log "  Web  → nginx ${APP_HOSTS[*]} → app container"
}
