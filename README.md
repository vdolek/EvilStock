# EvilStock

A personal application for tracking assets over time: stocks, funds and accounts. Built so far — the architecture with one sample feature (greetings: a list and a form to add one) across the database, the API and the Angular frontend.

> **Proprietary — all rights reserved.** This repository is public to read, not to use. No right to run, copy, modify or distribute the software is granted; see [LICENSE.txt](LICENSE.txt) and ask before you use anything.

## Stack

.NET 11 with ASP.NET Core MVC controllers, EF Core over PostgreSQL 18, Angular 22 on its own CSS over design tokens, OpenTelemetry. One process serves everything: `/api/*` goes to the API, `/health/*` to the probes, every other path returns the Angular app.

The frontend calls the API only through a client that Orval generates from `src/Api/openapi.json`, which the .NET build writes from the controllers and which is committed.

## Repository layout

All code lives in `src/` (solution `EvilStock.slnx`): `EvilStock.Host` is the only runnable project, `Api/` holds the API, its contracts and the OpenAPI document, `Business/` the business services and the domain kernel, `Data/` the EF Core model and migrations, `Tests/` the backend tests and `App/EvilStock.App` the Angular workspace.

Full project map: [CLAUDE.md](CLAUDE.md); conventions: `.claude/rules/`; design: [docs/sdd/](docs/sdd/README.md). Deployment: [deploy/README.md](deploy/README.md).

## Local development

### Prerequisites

- .NET SDK per `src/global.json` and PowerShell 7 (`pwsh`): the `dotnet r` scripts run in it.
- Node.js per `engines` in `src/App/EvilStock.App/package.json` and pnpm per its `packageManager`.
- Docker: the tests start their own PostgreSQL through Testcontainers, and the app runs against the development database:

  ```
  docker compose -f deploy/docker-compose.dev.yml up -d --wait
  ```

  It listens on `127.0.0.1:5433` with the credentials `src/EvilStock.Host/appsettings.Development.json` points at. The host migrates the database on startup.
- Trusted dev certificate: `dotnet dev-certs https --trust`

### Build and run

From `src/`:

```
dotnet tool restore          # once per clone: `r` is a local tool
dotnet r build
dotnet r run                 # https://localhost:5100 (Scalar UI at /scalar)
dotnet r run-app             # http://localhost:4200, proxying /api to the host on 5100
```

`dotnet r run` serves the API; the frontend at 4200 reloads on every change. In Development the database gets the user `dev@example.com` with the password `development-password`. The host serves the frontend itself from `src/EvilStock.Host/wwwroot` once `pnpm build` in `src/App/EvilStock.App` has written it.

### Everything in Docker

`dotnet r run-docker` builds the image from this repository and runs it with its own PostgreSQL at `http://localhost:8080`. Details in [deploy/README.md](deploy/README.md).

### Tests

```
dotnet r test                # backend tests; need Docker
dotnet r app-verify          # frontend format check, lint, build and unit tests
dotnet r e2e                 # Playwright against the published host; needs the development database
dotnet r ci                  # every check CI runs, in its order
```

`dotnet r e2e` publishes the host in Release and serves it on `http://127.0.0.1:5180` against the database `evilstock_e2e`. `E2E_CHROMIUM_PATH` points Playwright at a Chromium installed outside its own download.

### Configuration

Settings come from `appsettings.json`, overridden by environment variables with the prefix `EvilBrains__EvilStock__`; secrets come only from the environment. Logs and traces go over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; `docker compose -f deploy/docker-compose.dev.yml --profile telemetry up -d` starts a local Aspire Dashboard to receive them. The keys are listed in [deploy/README.md](deploy/README.md).
