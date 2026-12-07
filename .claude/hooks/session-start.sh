#!/bin/bash
# Prepares a Claude Code on the web container for building, testing and running EvilStock:
# Docker, the .NET SDK, PowerShell, PostgreSQL, the frontend packages, a warm restore and a dev
# certificate.
# Idempotent — every step is skipped when it is already done.
set -euo pipefail

# Local machines have their own toolchain; this only fixes up the remote container.
if [ "${CLAUDE_CODE_REMOTE:-}" != "true" ]; then
    exit 0
fi

readonly REPO="${CLAUDE_PROJECT_DIR:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
readonly DOTNET_ROOT_DIR=/usr/share/dotnet
readonly PWSH_VERSION=7.6.10
readonly CHROMIUM=/opt/pw-browsers/chromium

# The SDK image tag is the major.minor of the version src/global.json pins.
SDK_VERSION=$(sed -n 's/.*"version": *"\([0-9][0-9.]*\)".*/\1/p' "$REPO/src/global.json" | head -n 1)
readonly SDK_CHANNEL="${SDK_VERSION%.*}"
readonly SDK_IMAGE="mcr.microsoft.com/dotnet/sdk:$SDK_CHANNEL"

log() { echo "[session-start] $*"; }

# --- Docker ---------------------------------------------------------------------------------
# The SDK is copied out of a container image, and the tests and the dev database run in Docker.
# The egress policy blocks Docker Hub's blob CDN, so a pull reaches the manifest and none of the
# layers; mirror.gcr.io serves the same images and is allowed. The daemon reads the mirror at
# startup only.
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
if dotnet --list-sdks 2>/dev/null | grep -q "^${SDK_CHANNEL//./\\.}\."; then
    log ".NET SDK $SDK_CHANNEL already installed"
else
    install_dotnet
    log ".NET SDK $(dotnet --version) installed"
fi

# run-script (the `r` tool) targets an older runtime than the one the SDK image carries.
# The frontend build needs node and pnpm from /opt/node22/bin.
export DOTNET_ROLL_FORWARD=LatestMajor
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export PATH="$PATH:/root/.dotnet/tools:/opt/node22/bin"

if [ -n "${CLAUDE_ENV_FILE:-}" ]; then
    {
        echo 'export DOTNET_ROLL_FORWARD=LatestMajor'
        echo 'export DOTNET_CLI_TELEMETRY_OPTOUT=1'
        echo 'export DOTNET_NOLOGO=1'
        echo 'export PATH="$PATH:/root/.dotnet/tools:/opt/node22/bin"'
        # Playwright's own browser download is not reachable; the container carries Chromium.
        if [ -x "$CHROMIUM" ]; then
            echo "export E2E_CHROMIUM_PATH=$CHROMIUM"
        fi
    } >> "$CLAUDE_ENV_FILE"
fi

# --- PowerShell -----------------------------------------------------------------------------
# global.json sets scriptShell to pwsh, so every `dotnet r` script needs it. The NuGet package is
# reachable where the installers are not. 7.7.0 as a dotnet tool crashes on Linux at startup, so
# the version is pinned and a pwsh that does not start is replaced.
if pwsh -NoProfile -Command 'exit 0' >/dev/null 2>&1; then
    log "PowerShell already installed"
else
    log "installing PowerShell $PWSH_VERSION"
    dotnet tool uninstall --global PowerShell >/dev/null 2>&1 || true
    dotnet tool install --global PowerShell --version "$PWSH_VERSION" >/dev/null
fi

# --- PostgreSQL -----------------------------------------------------------------------------
# deploy/docker-compose.dev.yml runs PostgreSQL 18 on 127.0.0.1:5433 with the database and
# credentials appsettings.Development.json expects.
log "starting PostgreSQL"
docker compose --progress quiet -f "$REPO/deploy/docker-compose.dev.yml" up -d --wait

# --- Restore --------------------------------------------------------------------------------
log "installing the frontend packages"
pnpm --dir "$REPO/src/App/EvilStock.App" install --frozen-lockfile >/dev/null

cd "$REPO/src"
log "restoring tools and packages"
dotnet tool restore >/dev/null
dotnet restore >/dev/null
dotnet dev-certs https >/dev/null

log "ready — run 'dotnet r build', 'dotnet r test' or 'dotnet r run' from src/"
