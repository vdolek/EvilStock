# EvilStock

Osobní aplikace pro sledování majetku v čase: akcie, fondy, kryptoměny a zaměstnanecké akcie. Nahrává exporty, stahuje účty, ceny a transakce peněženek a na přehledu ukazuje vývoj jejich hodnoty.

> **Proprietární software, všechna práva vyhrazena.** Právo software spouštět, kopírovat, měnit ani šířit se neuděluje; viz [LICENSE.txt](LICENSE.txt). Před jakýmkoli použitím se zeptejte.

## Technologie

.NET 11 s kontrolery ASP.NET Core MVC, EF Core nad PostgreSQL 18, Angular 22 s vlastním CSS nad design tokeny, OpenTelemetry. Vše obsluhuje jeden proces: `/api/*` jde do API, `/health/*` na sondy a každá jiná cesta vrací aplikaci v Angularu.

Frontend volá API jen přes klienta, kterého Orval generuje z `src/Api/openapi.json`. Ten dokument zapisuje build .NET z kontrolerů a je v repozitáři.

## Rozvržení repozitáře

Všechen kód je v `src/` (řešení `EvilStock.slnx`): `EvilStock.Host` je jediný spustitelný projekt, `Api/` nese API, jeho kontrakty a dokument OpenAPI, `Business/` business služby a doménové jádro, `Data/` model EF Core a migrace, `Tests/` testy backendu a `App/EvilStock.App` workspace Angularu.

Úplná mapa projektu: [CLAUDE.md](CLAUDE.md); konvence: `.claude/rules/`; návrh: [docs/sdd/](docs/sdd/README.md). Nasazení: [deploy/README.md](deploy/README.md).

## Lokální vývoj

### Předpoklady

- .NET SDK podle `src/global.json` a PowerShell 7 (`pwsh`): běží v něm skripty `dotnet r`.
- Node.js podle `engines` v `src/App/EvilStock.App/package.json` a pnpm podle jeho `packageManager`.
- Docker: testy si přes Testcontainers spouštějí vlastní PostgreSQL a aplikace běží proti vývojové databázi:

  ```
  docker compose -f deploy/docker-compose.dev.yml up -d --wait
  ```

  Poslouchá na `127.0.0.1:5433` s údaji, na které míří `src/EvilStock.Host/appsettings.Development.json`. Host databázi migruje při startu.
- Důvěryhodný vývojový certifikát: `dotnet dev-certs https --trust`

### Sestavení a spuštění

Ze složky `src/`:

```
dotnet tool restore          # jednou po naklonování: `r` je lokální nástroj
dotnet r build
dotnet r run                 # https://localhost:5100 (Scalar na /scalar)
dotnet r run-app             # http://localhost:4200, /api přeposílá na host na portu 5100
```

`dotnet r run` obsluhuje API; frontend na portu 4200 se při každé změně načte znovu. V prostředí Development dostane databáze uživatele `dev@example.com` s heslem `development-password`. Host obsluhuje frontend sám ze `src/EvilStock.Host/wwwroot`, jakmile ho tam `pnpm build` v `src/App/EvilStock.App` zapíše.

### Vše v Dockeru

`dotnet r run-docker` sestaví image z tohoto repozitáře a spustí ho s vlastním PostgreSQL na `http://localhost:8080`. Podrobnosti jsou v [deploy/README.md](deploy/README.md).

### Testy

```
dotnet r test                # testy backendu; potřebují Docker
dotnet r app-verify          # frontend: kontrola formátu, lint, build a unit testy
dotnet r e2e                 # Playwright proti publikovanému hostu; potřebuje vývojovou databázi
dotnet r ci                  # všechny kontroly, které běží v CI, v jejím pořadí
```

`dotnet r e2e` publikuje host v konfiguraci Release a obsluhuje ho na `http://127.0.0.1:5180` proti databázi `evilstock_e2e`. `E2E_CHROMIUM_PATH` nasměruje Playwright na Chromium nainstalované mimo jeho vlastní stažení.

### Konfigurace

Nastavení je v `appsettings.json` a přepisují ho proměnné prostředí s předponou `EvilBrains__EvilStock__`; tajemství přicházejí jen z prostředí. Logy a trasy jdou přes OTLP, když je nastavená `OTEL_EXPORTER_OTLP_ENDPOINT`; `docker compose -f deploy/docker-compose.dev.yml --profile telemetry up -d` spustí lokální Aspire Dashboard, který je přijímá. Klíče vyjmenovává [deploy/README.md](deploy/README.md).
