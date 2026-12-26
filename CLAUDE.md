# EvilStock

A personal application that tracks assets over time — stocks, funds, accounts; `docs/sdd/` is
its binding design, `docs/adr/` the decisions behind it.

.NET 11, PostgreSQL 18, Angular 22. `src/global.json` pins the
SDK; `.claude/hooks/session-start.sh` takes the image tag from it. The frontend needs Node.js per
`engines` and pnpm per `packageManager` in `src/App/EvilStock.App/package.json`; CI takes Node.js
from `.node-version` beside it, the image from the `Dockerfile`'s `node` tag; a major bump changes both.

## Solution map

All .NET code lives in `src/` (solution `EvilStock.slnx`). `EvilStock.Host` is the only runnable
project: one process serves `/api/**`, `/health/live`, `/health/ready` and the Angular app's
`index.html` on every other path. `Api/EvilStock.Api` is the API as a library, `Api.Contract` the
DTOs, `Api/openapi.json` the OpenAPI document the build writes. `Business/EvilStock.Business` holds
the business services, `Business/EvilStock.Domain` the dependency-free shared kernel.
`Data/EvilStock.Data` is the EF Core model (PostgreSQL) and the way to the database;
`Data.Migrations` its migrations. `Tests/EvilStock.Tests` holds the backend tests (NUnit).
`App/EvilStock.App` is the Angular workspace, outside the solution; its production build lands in
`EvilStock.Host/wwwroot`.

The rules are in `.claude/rules/` and load themselves — always, or when a file in their area is
read. Detail sits next to what it describes: `docs/sdd/`, `deploy/README.md` and the `run-app`
skill.

## Project rules

- `/security-review` (`github.md`) also covers authentication, the isolation of users' data,
  uploaded files and an external source.
- Real data that must never appear here: holdings, amounts, account numbers and wallet addresses.
- `add` and `commit` go in one call.
- A pwsh script sets `Set-StrictMode` and `$ErrorActionPreference`.

## Commands

Run everything from `src/`; `r` is a local tool, `dotnet tool restore` once per clone.

- `dotnet r build` — build solution (Release, warnings as errors); writes `Api/openapi.json`
- `dotnet r test` — backend tests; iterate with `dotnet r test -- --no-build --filter FullyQualifiedName~<type>`
- `dotnet r format` / `format-check` — format / verify formatting
- `dotnet r app-verify` — frontend install, format check, lint, build and tests
- `dotnet r e2e` — Playwright tests against the published host; needs the dev PostgreSQL
- `dotnet r check-openapi` / `check-migrations` — `Api/openapi.json` committed / no pending model changes
- `dotnet r ai-check` — verify the AI instruction length limits
- `dotnet r ci` — every check above, in CI order
- `dotnet r run` — run at `https://localhost:5100` (Scalar at `/scalar` in dev); needs the PostgreSQL
  of `deploy/docker-compose.dev.yml` on port 5433
- `dotnet r run-app` — `ng serve` at `http://localhost:4200`, proxying to the host on 5100
- `dotnet r run-docker` — the image with its own PostgreSQL at `http://localhost:8080`
- `dotnet r add-migration` / `remove-migration` / `generate-sql-script` — EF migrations

In `App/EvilStock.App`: `pnpm api` regenerates the API client, `pnpm test`, `pnpm lint` and
`pnpm verify` run one check of the frontend.
