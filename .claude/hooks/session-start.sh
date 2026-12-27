#!/bin/bash
# Prepares a Claude Code on the web container for the application: Docker, the .NET SDK, PowerShell,
# PostgreSQL, the frontend packages, a warm restore and a dev certificate. Sources
# .claude/hooks/session-start.project.sh, where there is one, for what only this application
# needs. Idempotent.
set -euo pipefail

# Local machines have their own toolchain; this only fixes up the remote container.
if [ "${CLAUDE_CODE_REMOTE:-}" != "true" ]; then
    exit 0
fi

readonly REPO="${CLAUDE_PROJECT_DIR:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
readonly DOTNET_ROOT_DIR=/usr/share/dotnet
readonly PWSH_VERSION=7.6.10
readonly NODE_MAJOR=26
readonly NODE_DIR="/opt/node$NODE_MAJOR"
readonly CHROMIUM=/opt/pw-browsers/chromium

# The SDK image tag is the major.minor of the version src/global.json pins.
SDK_VERSION=$(sed -n 's/.*"version": *"\([0-9][0-9.]*\)".*/\1/p' "$REPO/src/global.json" | head -n 1)
readonly SDK_CHANNEL="${SDK_VERSION%.*}"
readonly SDK_IMAGE="mcr.microsoft.com/dotnet/sdk:$SDK_CHANNEL"

log() { echo "[session-start] $*"; }

# --- Docker ---------------------------------------------------------------------------------
# The SDK, the tests and the dev database need Docker. Egress blocks Docker Hub's layers, so the
# daemon pulls through mirror.gcr.io, which it reads at startup only.
start_docker() {
    mkdir -p /etc/docker
    cat > /etc/docker/daemon.json <<'JSON'
{
  "registry-mirrors": ["https://mirror.gcr.io"]
}
JSON

    if docker info >/dev/null 2>&1; then
        log "docker daemon already running"
        return 0
    fi

    log "starting docker daemon"
    nohup dockerd >/var/log/dockerd.log 2>&1 &
    for _ in $(seq 1 30); do
        docker info >/dev/null 2>&1 && break
        sleep 1
    done
    docker info >/dev/null 2>&1 || { log "docker daemon did not start"; exit 1; }
}

start_docker

# --- .NET SDK -------------------------------------------------------------------------------
# The egress policy blocks builds.dotnet.microsoft.com, so dotnet-install.sh cannot reach the
# SDK. mcr.microsoft.com is allowed, so the SDK is copied out of the official image instead.
install_dotnet() {
    log "pulling $SDK_IMAGE"
    docker pull --quiet "$SDK_IMAGE" >/dev/null

    local container
    container=$(docker create "$SDK_IMAGE")
    mkdir -p "$DOTNET_ROOT_DIR"
    docker cp "$container:$DOTNET_ROOT_DIR/." "$DOTNET_ROOT_DIR/"
    docker rm "$container" >/dev/null
    ln -sf "$DOTNET_ROOT_DIR/dotnet" /usr/local/bin/dotnet
}

# A container kept from an earlier session can hold the SDK of the previous major.
if grep -q "^${SDK_CHANNEL//./\\.}\." <<< "$(dotnet --list-sdks 2>/dev/null || true)"; then
    log ".NET SDK $SDK_CHANNEL already installed"
else
    install_dotnet
    log ".NET SDK $(dotnet --version) installed"
fi

# --- Node.js and pnpm -----------------------------------------------------------------------
# The official archive of the newest release of the major, checked against its checksum list. It moves
# to its place only once unpacked, so an interrupted install is not taken for a finished one.
install_node() {
    local dist="https://nodejs.org/dist/latest-v$NODE_MAJOR.x" download archive
    download=$(mktemp -d)
    curl -fsSL --retry 3 "$dist/SHASUMS256.txt" -o "$download/SHASUMS256.txt"
    archive=$(sed -n 's/.*  \(node-v[0-9.]*-linux-x64\.tar\.xz\)$/\1/p' "$download/SHASUMS256.txt")
    curl -fsSL --retry 3 "$dist/$archive" -o "$download/$archive"
    (cd "$download" && sha256sum --check --ignore-missing --status SHASUMS256.txt) ||
        { log "checksum of $archive does not match"; exit 1; }
    rm -rf "$NODE_DIR" "$NODE_DIR.new"
    mkdir -p "$NODE_DIR.new"
    tar -xJf "$download/$archive" -C "$NODE_DIR.new" --strip-components=1 --no-same-owner
    mv "$NODE_DIR.new" "$NODE_DIR"
    rm -rf "$download"
}

if [ -x "$NODE_DIR/bin/node" ]; then
    log "Node.js $NODE_MAJOR already installed"
else
    install_node
    log "Node.js $("$NODE_DIR/bin/node" --version) installed"
fi

# run-script (the `r` tool) targets an older runtime than the one the SDK image carries.
# The frontend build needs node and pnpm from $NODE_DIR/bin, ahead of the container's own Node.js.
export DOTNET_ROLL_FORWARD=LatestMajor
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export PATH="$NODE_DIR/bin:$PATH:/root/.dotnet/tools"

if [ -n "${CLAUDE_ENV_FILE:-}" ]; then
    {
        echo 'export DOTNET_ROLL_FORWARD=LatestMajor'
        echo 'export DOTNET_CLI_TELEMETRY_OPTOUT=1'
        echo 'export DOTNET_NOLOGO=1'
        echo "export PATH=\"$NODE_DIR/bin:\$PATH:/root/.dotnet/tools\""
        # Playwright's own browser download is not reachable; the container carries Chromium.
        if [ -x "$CHROMIUM" ]; then
            echo "export E2E_CHROMIUM_PATH=$CHROMIUM"
        fi
    } >> "$CLAUDE_ENV_FILE"
fi

# pnpm at the version packageManager in package.json pins.
PNPM_SPEC=$(node -p 'require(process.argv[1]).packageManager' "$REPO/src/App/EvilStock.App/package.json")
readonly PNPM_SPEC
if [ "$(cd / && "$NODE_DIR/bin/pnpm" --version 2>/dev/null || true)" = "${PNPM_SPEC#pnpm@}" ]; then
    log "$PNPM_SPEC already installed"
else
    log "installing $PNPM_SPEC"
    npm install --global --no-audit --no-fund "$PNPM_SPEC" >/dev/null
fi

# --- PowerShell -----------------------------------------------------------------------------
# Every `dotnet r` script runs in pwsh, installed as a dotnet tool. 7.7.0 crashes on Linux at
# startup, so the version is pinned and a pwsh that does not start is replaced.
if pwsh -NoProfile -Command 'exit 0' >/dev/null 2>&1; then
    log "PowerShell already installed"
else
    log "installing PowerShell $PWSH_VERSION"
    dotnet tool uninstall --global PowerShell >/dev/null 2>&1 || true
    dotnet tool install --global PowerShell --version "$PWSH_VERSION" >/dev/null
fi

# --- PostgreSQL -----------------------------------------------------------------------------
# deploy/docker-compose.dev.yml runs the PostgreSQL the application needs. The container's own
# server is older and stays down, so that it does not hold port 5432.
log "starting PostgreSQL"
service postgresql stop >/dev/null 2>&1 || true
docker compose --progress quiet -f "$REPO/deploy/docker-compose.dev.yml" up -d --wait

# --- This application -----------------------------------------------------------------------
readonly PROJECT_HOOK="$REPO/.claude/hooks/session-start.project.sh"
if [ -f "$PROJECT_HOOK" ]; then
    # shellcheck source=/dev/null
    source "$PROJECT_HOOK"
fi

# --- Restore --------------------------------------------------------------------------------
readonly FRONTEND="$REPO/src/App/EvilStock.App"
if [ -f "$FRONTEND/pnpm-lock.yaml" ]; then
    log "installing the frontend packages"
    pnpm --dir "$FRONTEND" install --frozen-lockfile >/dev/null
fi

cd "$REPO/src"
log "restoring tools and packages"
dotnet tool restore >/dev/null
dotnet restore >/dev/null
dotnet dev-certs https >/dev/null

log "ready — run 'dotnet r build', 'dotnet r test' or 'dotnet r run' from src/"
