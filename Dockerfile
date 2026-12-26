# syntax=docker/dockerfile:1

ARG DOTNET_VERSION=11.0

# Only what the restore reads: with no project file changed the output is byte for byte the same, so
# the COPY of it below keeps its cache key and the restore stays cached.
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS projects
COPY src/ /projects/
RUN find /projects -type f \
        ! -name '*.csproj' \
        ! -name 'Directory.*.props' \
        ! -name 'global.json' \
        -delete \
    && find /projects -depth -type d -empty -delete

# The Angular build. It writes to ../../EvilStock.Host/wwwroot, so the workspace keeps its place in src/.
FROM node:26-alpine AS app
WORKDIR /source/src/App/EvilStock.App

COPY src/App/EvilStock.App/package.json src/App/EvilStock.App/pnpm-lock.yaml src/App/EvilStock.App/pnpm-workspace.yaml ./
RUN npm install --global --no-audit --no-fund "$(node -p 'require("./package.json").packageManager')" \
    && pnpm install --frozen-lockfile

COPY src/Api/openapi.json /source/src/Api/
COPY src/App/EvilStock.App/ ./
# CI has already linted and tested this commit; the image only generates the client and bundles.
RUN pnpm build

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build

# The SDK is resolved from the working directory, so it must hold global.json; elsewhere the pin is
# silently ignored and the image builds on the base image's SDK.
WORKDIR /source/src

# Compiled ahead of time for the final image, so the first requests after a start do not wait for the JIT. Without
# TieredPGO, which would slow the next dozen down with profiling.
ARG TARGETARCH
COPY --from=projects /projects ./
RUN dotnet restore EvilStock.Host/EvilStock.Host.csproj \
        --os linux-musl \
        --arch ${TARGETARCH} \
        -p:PublishReadyToRun=true

COPY src/ ./
COPY --from=app /source/src/EvilStock.Host/wwwroot/ ./EvilStock.Host/wwwroot/

ARG VERSION=0.0.0
ARG SOURCE_REVISION=
ARG SOURCE_DATE=
ARG BUILD_DATE=
RUN dotnet publish EvilStock.Host/EvilStock.Host.csproj \
        --configuration Release \
        --os linux-musl \
        --arch ${TARGETARCH} \
        --no-self-contained \
        --no-restore \
        --output /app \
        -p:PublishReadyToRun=true \
        -p:TieredPGO=false \
        -p:OpenApiGenerateDocuments=false \
        -p:Version=${VERSION} \
        -p:SourceRevisionId=${SOURCE_REVISION} \
        -p:SourceDate=${SOURCE_DATE} \
        -p:BuildDate=${BUILD_DATE}

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION}-alpine AS final

# The Alpine image turns globalization off and carries no ICU, which silently makes every culture aware
# comparison ordinal, and it carries no time zones.
RUN apk add --no-cache icu-data-full icu-libs tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

WORKDIR /app
COPY --from=build /app .

# The image is published to a public registry and travels without the repository around it
COPY LICENSE.txt .

USER $APP_UID
EXPOSE 8080

# busybox wget: the runtime image ships no other HTTP client.
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD wget --quiet --spider http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "EvilBrains.EvilStock.Host.dll"]
