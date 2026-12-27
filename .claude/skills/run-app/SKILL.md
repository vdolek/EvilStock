---
name: run-app
description: Run EvilStock locally — one host serving the API and the Angular frontend — and verify the app works. Use for AI validation and testing of the running application.
---

# Run EvilStock

`Start-EvilStock.ps1` next to this file is how a validation runs the app: every run takes a port
and a database of its own. `dotnet r run` and the `evilstock` preview server share the fixed 5100
and belong to whoever took it first.

## Prerequisites

Toolchain, certificate and the PostgreSQL of `deploy/docker-compose.dev.yml` per `README.md`;
`-PostgresHost` and the parameters beside it reach another server. In Claude Code on the web
`.claude/hooks/session-start.sh` prepares all of it at session start.

## Run

From the repository root. The start installs the frontend packages, builds the frontend into
`src/EvilStock.Host/wwwroot`, builds the solution, starts the host in Development, waits for
`/health/ready` and prints the URL, and nothing but the URL, on stdout. `-Stop` kills the run's
host, drops its database and removes its files; the script's header documents the parameters.

```bash
pwsh .claude/skills/run-app/Start-EvilStock.ps1                    # → https://localhost:41449
pwsh .claude/skills/run-app/Start-EvilStock.ps1 -Stop -Port 41449
```

## Verify

`$url` is what the start printed. The run is Development, so Scalar is at `$url/scalar`.

- `curl -sk $url/health/ready` → `Healthy` with the `database` check; `503` is an unreachable
  database, and `/health/live` answers even then.
- `curl -sk $url/api/accounts` → `401` without a sign-in.
- `GET /api/nope` → `404` as `application/problem+json`, never the app's HTML.
- `$url` shows the sign-in page; the seed of `appsettings.Development.json` signs in to Přehled.
  A browser check launches Playwright's Chromium with `ignoreHTTPSErrors`, and `executablePath`
  from `E2E_CHROMIUM_PATH` where it is set.

## Screenshots

From `src/App/EvilStock.App`, against a run filled with made-up data; writes `<screen>-desktop.png`
and `<screen>-mobile.png` and fails on a page that throws or ends on another path. A state reached
only by a click is captured by hand in the same sizes and names.

```bash
pnpm screenshots <url> <dir> <screen>=</path> [<screen>=</path> …]
```
