# Deployment

The application runs as a single container image published to `ghcr.io/vdolek/evilstock`. All state
lives in PostgreSQL, which is not part of the image.

## Image

Built from the repository root `Dockerfile`; the build context is the root and the solution lives in `src/`. `.dockerignore` excludes everything outside `src/` except `LICENSE.txt`.

- `node:26-alpine` installs the pnpm version `packageManager` names, generates the API client from `src/Api/openapi.json` and builds the Angular app into `src/EvilStock.Host/wwwroot`. It runs no lint and no tests; CI does.
- `sdk:11.0` restores and publishes `EvilStock.Host` with `OpenApiGenerateDocuments=false`, taking `wwwroot` from the Node stage.
- `aspnet:11.0-alpine` runs it as the image's non-root user on port 8080, with ICU and `tzdata` added and globalization not invariant. Entry point `EvilBrains.EvilStock.Host.dll` — `src/Directory.Build.props` renames the assembly.
- `HEALTHCHECK` calls `/health/live` through busybox `wget`.

The host runs from publish output only: the static asset manifest with the compressed variants is produced by `dotnet publish`.

## Registry tags

`.github/workflows/Docker.yml` calls `CI.yml` as a reusable workflow and only builds if it passes, so nothing is published from a commit that fails lint, build or tests.

After it publishes an image from `master` or a release, `.github/workflows/docker-home.yml` starts the `update-app` workflow in `docker-home`, which deploys `edge` to staging and a release to production. It needs the secret `DOCKER_HOME_TOKEN`, a fine-grained token with *Actions: Read and write* on `docker-home` only; when it is missing or expired, the workflow fails and the image stays undeployed until the workflow runs again, after the next published image or started by hand with the version.

| Trigger | Tags |
| --- | --- |
| Push to `master` | `edge`, `master-<sha>` |
| Weekly, Monday 03:17 UTC, from `master` without the build cache | `edge` |
| Published release `v1.2.3` | `1.2.3`, `1.2`, `1`, `latest` |
| Published prerelease | the version only, never `latest` |
| Manual run from another branch | the branch name |

The weekly build brings the security updates of the base images to `edge` only; `latest` gets them with the next release.

A manual run from another branch gets its branch name because an empty tag list pushes nothing and leaves the provenance attestation without a digest to sign.

The release tag also becomes the assembly version, through the `VERSION` build argument; any other published build is `<last release>-edge.<commits since>`. `SOURCE_REVISION` and `SOURCE_DATE` carry the commit and its date, `BUILD_DATE` the date of the build. A build without the arguments is `0.0.0`. `GET /version` answers with all four, to anyone.

The provenance statement is stored on GitHub, not in the registry. Verify with `gh attestation verify oci://ghcr.io/vdolek/evilstock --repo vdolek/EvilStock`.

## Configuration

Settings come from `appsettings.json`, overridden by environment variables with the prefix `EvilBrains__EvilStock__` (`:` becomes `__`). Secrets come only from the environment.

- `ASPNETCORE_ENVIRONMENT` (top-level key, default `Production`) — `Production`, `Staging` or `Development`. Outside `Production` the application shows the name to a signed-in user. `Staging` otherwise behaves as `Production`; `Development` is for local runs only, it maps Scalar, runs without HSTS and lets EF Core log parameter values.

- `ConnectionString` (no default) — PostgreSQL 18 or later. The role creates the tables on the first start.
- `Database__MigrateOnStartup` (default `true`) — apply pending migrations before serving.
- `Hosting__BehindReverseProxy`, `Hosting__KnownProxyNetworks`, `Hosting__HttpsRedirection` — below.
- `AllowedHosts` (top-level key, default `*`) — the hosts the application answers to; any other gets 400.
- `Auth__Jwt__Key` (no default, secret) — at least 32 characters; signs the access tokens. Every replica uses the same key; after a change each session renews its access token on its next request.
- `Auth__Seed__Email`, `Auth__Seed__Password` (no default) — the user created at start while the database holds none. The password has 12 to 128 characters. An existing user is never changed; the password changes in the application.
- `Auth__Jwt__AccessTokenExpiration`, `Auth__RefreshToken__*`, `Auth__Lockout__*` — the sign-in lifetimes and the lockout; `appsettings.json` holds the defaults.
- `Downloads__Enabled` (default `true`), `Downloads__Interval` (default `01:00:00`, a minute to an hour) — the background download of rates and prices. Every replica checks each minute, from a minute after the start, and downloads once the last download of any replica or a manual one started an interval ago; a PostgreSQL session advisory lock lets one download at a time. A connection pooler in front of PostgreSQL runs in session mode.

- `SourceKeys__EncryptionKey` (no default, secret) — 32 bytes in Base64 (`openssl rand -base64 32`); encrypts the Trading 212 and NodeReal keys, which are set in the app under Nastavení → Připojení and stored in the database. Every replica uses the same key. Without it no key is saved and neither source is read; after a change the saved keys cannot be read and are set again. The host refuses to start while `Trading212__ApiKey`, `Trading212__ApiSecret` or `Wallets__NodeRealApiKey` is still set.
- The Trading 212 key of the Invest account needs only the read permissions `account`, `history:orders`, `history:dividends`, `history:transactions`, `metadata`, `portfolio` and `pies:read`, never `orders:execute` or `pies:write`, and is restricted to the server's IP address. It is created in the Trading 212 app under Settings → API (Beta).
- `Trading212__BaseUrl` (default `https://live.trading212.com/`, or `https://demo.trading212.com/`), `Trading212__AccountName` (default `Invest`), `Trading212__CashPortfolioName` (default `Hotovost`), `Trading212__Interval` (default `01:00:00`, 15 minutes to a day) — the account and portfolio names the download creates, and how often it runs. Every replica checks each minute and downloads once the last run started an interval ago, under its own advisory lock; a manual download starts within a minute.
- The NodeReal key, set in Nastavení → Připojení, reads the Ethereum and BNB Smart Chain addresses of the wallet download; without it the download skips both networks with a warning. Requests to NodeReal are at least two seconds apart, within the free plan.

## Outbound access

The container reaches `https://api.cnb.cz` for exchange rates, `https://www.cnb.cz` for the repo rate, `https://data.csu.gov.cz` for the consumer price index, `https://query1.finance.yahoo.com` for prices, `https://live.trading212.com` for the Trading 212 account, and for the wallet download `https://blockstream.info` (Bitcoin), `https://api.mainnet-beta.solana.com` (Solana), `https://xrplcluster.com` (XRP), `https://eth-mainnet.nodereal.io` (Ethereum) and `https://bsc-mainnet.nodereal.io` (BNB Smart Chain).

## Reverse proxy

Three keys under `EvilBrains:EvilStock:Hosting` adapt the pipeline to what sits in front of it:

- `BehindReverseProxy` (default `false`) calls `UseForwardedHeaders` first, honouring `X-Forwarded-For` and `X-Forwarded-Proto`, with `KnownProxies` cleared, `KnownIPNetworks` set to `KnownProxyNetworks` and `ForwardLimit = 1`. It needs `KnownProxyNetworks`; without it the host does not start.
- `KnownProxyNetworks` (default empty) lists CIDR ranges, such as `10.244.0.0/16`. With `BehindReverseProxy` on, forwarded headers are honoured only from an address in them. As environment variables its entries are `EvilBrains__EvilStock__Hosting__KnownProxyNetworks__0`, `__1` and so on; a single value without an index stops the host at startup, as does a malformed range.
- `HttpsRedirection` (default `true`) turns `UseHttpsRedirection` off where something in front already redirects. `/health/*` is excluded from redirection either way.

The proxy forwards the original `Host` header; `AllowedHosts` lists it. It sets `X-Forwarded-For` to the address of the connection it received, or appends that address as the last entry, and overwrites `X-Forwarded-Proto`; the host takes only the last entry, so a value the caller sent never names the client.

## Health endpoints

- `/health/live` checks nothing but the process. It answers only after the startup migrations finish.
- `/health/ready` checks the database connection.

Both answer `200` when healthy and `503` otherwise, over plain HTTP. A probe sends `Host: localhost` or another host in `AllowedHosts`.

## Several replicas

The host keeps no state of its own, so any number of replicas can run behind one proxy against one database.

- Every replica migrates on startup. EF Core holds a database lock while migrating; replicas starting together wait for each other, and the later ones find nothing to apply.
- The alternative is `Database__MigrateOnStartup=false` on every replica and a separate rollout step that applies the idempotent `database.sql` CI publishes as an artifact (`dotnet r generate-sql-script` builds the same file locally).
- The limits on sign-in attempts per client address (an IPv4 address or an IPv6 /64) are counted in each replica, so N replicas allow N times the attempts; the lockout of an e-mail for a client address is shared through the database.
- Startup and liveness probes call `/health/live`, so the startup probe allows the slowest migration. Readiness calls `/health/ready`.

## Telemetry

Logs go to the console always: JSON outside `Development`. Logs and traces are exported over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; every exporter setting comes from the standard `OTEL_*` variables. Requests to `/api/**` are traced and logged one entry each; a background download is traced from its start. The service name is `evilstock`; `deployment.environment.name` of every exported log and trace carries the ASP.NET Core environment; the console prints it once, at start.

For Seq:

```
OTEL_EXPORTER_OTLP_ENDPOINT=https://<seq>/ingest/otlp
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
OTEL_EXPORTER_OTLP_HEADERS=X-Seq-ApiKey=<key>
```

## Compose stack

`docker-compose.yml` runs the application; `.env` next to it (gitignored, `.env.example` documents the keys) holds the variables.

The database is not part of the stack — `EVILSTOCK_CONNECTION_STRING` points at an existing PostgreSQL.

`EVILSTOCK_ENVIRONMENT` is the environment, `Production` unless set; a staging stack sets `Staging` and, on the Docker host of another stack, a `COMPOSE_PROJECT_NAME` of its own such as `evilstock-staging`, without which it replaces that stack.

The service is published over plain HTTP for a reverse proxy that terminates TLS, so it sets `BehindReverseProxy=true` and `HttpsRedirection=false`. `EVILSTOCK_HOST` is the public host name; the stack sets `AllowedHosts` to it and `localhost`, which the container health check calls. The port is published on every interface (`EVILSTOCK_PORT` picks the host port) for a proxy on another machine. `EVILSTOCK_PROXY_NETWORK` (required) is the single `KnownProxyNetworks` entry: the range the proxy connects from, such as its address with `/32`. Forwarded headers from any other address are ignored, so a caller that reaches the port directly sees its own address and scheme. A wrong range makes the application see the proxy as the client. Everything that reaches the port reaches the service over plain HTTP; Docker's published ports bypass `ufw` and `firewalld`, so only a `DOCKER-USER` rule limits them to the proxy. The `OTEL_EXPORTER_OTLP_*` variables pass through to the container.

```
cp .env.example .env   # then fill in the host name, the proxy range and the connection string
docker compose up -d
```

## Local application stack

`docker-compose.local.yml` (project name `evilstock-local`) builds the image from the repository and runs its own PostgreSQL next to it. `dotnet r run-docker` from `src/` is the whole command.

```
docker compose -f deploy/docker-compose.local.yml up --build
```

The application answers on `http://localhost:8080` (`EVILSTOCK_PORT` picks another host port). It runs as `Development`, which maps Scalar at `/scalar`, over plain HTTP with `HttpsRedirection` off. The image holds no `appsettings.Development.json`; the stack mounts it from `src/EvilStock.Host/`. The database publishes no port and keeps its data directory in a `tmpfs`: constant credentials, and the data dies with the container.

## Local development database

`docker-compose.dev.yml` is a separate stack (project name `evilstock-dev`) that runs PostgreSQL only, on `127.0.0.1:5433` with the credentials `src/EvilStock.Host/appsettings.Development.json` already points at. It is for development and the e2e tests, never for a deployment: the password is a constant and the data directory is a `tmpfs`, so `down` wipes the data.

```
docker compose -f deploy/docker-compose.dev.yml up -d --wait
```

`--wait` returns once the health check passes.

The `telemetry` profile adds the Aspire Dashboard as a local OTLP sink, UI on `http://localhost:18888`, OTLP on `127.0.0.1:4317` (gRPC) and `4318` (HTTP):

```
docker compose -f deploy/docker-compose.dev.yml --profile telemetry up -d --wait
```

The host exports to it when started with `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317`.
