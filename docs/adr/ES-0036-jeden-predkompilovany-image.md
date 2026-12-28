# ES-0036: Image staví `Dockerfile` ve třech fázích, s ReadyToRun a vypnutým `TieredPGO`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Nasazení a provoz
- **Důvod:** doložený

## Kontext

Backend a frontend podává jeden proces ([ES-0005](ES-0005-jeden-proces-a-jeden-origin.md)) a stav drží
jen databáze mimo aplikaci ([ES-0007](ES-0007-stav-jen-v-postgresql.md)). Image, jeho tagy a vydání
určuje [SHR-0008](shared/SHR-0008-image-verze-a-vydani.md), předkompilaci
[SHR-0015](shared/SHR-0015-predkompilovany-image-dotnet.md).

## Rozhodnutí

- Image staví vícestupňový `Dockerfile`: Node.js sestaví frontend, .NET SDK publikuje host
  a běhový image je ASP.NET na Alpine. Image nespouští lint ani testy.
- Host je předkompilovaný (ReadyToRun) a `TieredPGO` je vypnuté: profilování předkompilovaného
  kódu zpomalovalo další požadavky po startu. Obojí nastavuje projekt hostu.
- Image nese `HEALTHCHECK` na `/health/live`.
- Vzorový stack kontejneru odebírá všechny capabilities a zakazuje získání nových práv.
- Prostředí Production, Staging a Development určuje `ASPNETCORE_ENVIRONMENT`; bez něj platí
  Production a Development je jen pro vývoj.

Podrobnosti nese [deploy/README.md](../../deploy/README.md), Image a Tagy v registru.

## Zvažované alternativy

- Překlad jen za běhu: platil do 2026-12-26 ([ES-0025](superseded/ES-0025-jeden-image.md)). První
  požadavky po startu čekaly na překlad kódu.
- `TieredPGO` zapnuté: platilo do 2026-12-27. Profilování předkompilovaného kódu zpomalovalo další
  požadavky po startu.

## Důsledky

- Nasazení je jeden kontejner a jeho proměnné prostředí.
- Mimo Development host běží jen z výstupu `dotnet publish`, tedy z image nebo z publikace.

## Zdroje

- [deploy/README.md](../../deploy/README.md)
- [Dockerfile](../../Dockerfile),
  [EvilStock.Host.csproj](../../src/EvilStock.Host/EvilStock.Host.csproj),
  [docker-compose.yml](../../deploy/docker-compose.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#351](https://github.com/vdolek/EvilStock/pull/351)
