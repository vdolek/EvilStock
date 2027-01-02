# SDD-001 — Architektura

- **Stav:** platí
- **Související SDD:** [002](sdd-002-vzhled.md), [006](sdd-006-zdroje-dat.md)

## Rozsah

Celkový tvar aplikace: běhový model, projekty, vrstvy a povolené závislosti, technologie,
smlouva mezi backendem a frontendem, konfigurace a provoz ve více instancích.
`.claude/rules/` nese z tohoto návrhu invarianty pro práci s kódem, `deploy/README.md` postup
nasazení.

## Popis

### Běhový model

Jedna aplikace, jeden proces. `EvilStock.Host` obsluhuje `/api/**` jako REST API,
`/health/live` a `/health/ready` jako sondy, `/version` jako údaje o sestavení a na každé jiné cestě vrací `index.html` frontendu,
komprimovaný a s `Cache-Control: no-cache`, takže prohlížeč po nasazení načte novou verzi.
Frontend je jednostránková aplikace v Angularu: běží v prohlížeči a se serverem mluví jen přes
API, ze stejného originu.

Stav drží jen PostgreSQL. Server mimo databázi nedrží nic, co by musel sdílet s jinou instancí.

Nasazení je jeden image. Databáze do image nepatří; connection string míří na
existující PostgreSQL.

### Projekty

Kód žije v `src/`, řešení `EvilStock.slnx`:

| Projekt | Odpovědnost |
| --- | --- |
| `EvilStock.Host` | kompoziční root; jediný spustitelný projekt |
| `Api/EvilStock.Api` | kontrolery, chybové odpovědi, sondy, popis API; jako knihovna |
| `Api/EvilStock.Api.Contract` | DTO požadavků a odpovědí, bez logiky |
| `Business/EvilStock.Business` | business logika |
| `Business/EvilStock.Domain` | doménové jádro bez závislostí: enumerace, konstanty, čistá pravidla |
| `Data/EvilStock.Data` | EF Core model a přístup k databázi |
| `Data/EvilStock.Data.Migrations` | migrace |
| `Tests/EvilStock.Tests` | testy backendu |
| `App/EvilStock.App` | Angular frontend; mimo řešení .NET |

### Vrstvy

```
Host → Api, Business, Data, Data.Migrations
App → (HTTP) → Api → Business → Data ← Data.Migrations
Api, Business → Api.Contract
Api, Business, Api.Contract, Data, Data.Migrations → Domain
```

- Šipka je závislost; jiná neexistuje. Host je kompoziční root a skládá zbytek.
- Povolené i zakázané směry drží testy vrstvení.
- Frontend renderuje a sbírá vstup; rozhoduje server.
- API nesahá na databázi; jde přes business službu.
- Business služba vrací kontraktní DTO; druhá sada modelů ani mapovací vrstva neexistuje.
- Entity v `Data` jsou jen schéma. Čisté doménové pravidlo žije v `Domain` a testuje se bez
  databáze.

### Technologie

.NET 11, ASP.NET Core s MVC kontrolery, EF Core nad PostgreSQL 18, Angular 22 s vlastním CSS
nad design tokeny, bez knihovny komponent. Testy backendu NUnit nad PostgreSQL v kontejneru,
testy frontendu Vitest s Testing Library, end-to-end testy Playwright na desktopu i mobilu.
Logy a trasy jdou přes `ILogger` a OpenTelemetry; export přes OTLP je volitelný a zapíná ho
proměnná prostředí.

### Smlouva backend–frontend

Zdrojem pravdy o API jsou kontrolery a DTO. Build z nich generuje dokument OpenAPI 3.1
`src/Api/openapi.json`, který je v repozitáři a mění se ve stejném commitu jako kód, který ho
mění. Frontend volá API jen klientem, kterého z tohoto dokumentu generuje Orval; ručně psaný
HTTP kód ve frontendu není. Chyby vrací API jako ProblemDetails, chybu vstupu jako
`ValidationProblemDetails` se stavem 400. Neznámá cesta pod `/api/` vrací 404 jako JSON, nikdy
stránku frontendu.

### Konfigurace

Nastavení bez tajemství — přepínač migrace při startu, chování za reverzní proxy — jsou
v `appsettings.json` a přepisují se proměnnými prostředí s prefixem `EvilBrains__EvilStock__`.
Secrets, včetně connection stringu nasazení, přicházejí jen z proměnných prostředí. Výjimkou
jsou klíče zdrojů dat podle [SDD-006](sdd-006-zdroje-dat.md): zadává je uživatel a v databázi
jsou zašifrované klíčem z proměnné prostředí. Repozitář nenese žádný secret.

### Prostředí

Aplikace běží v prostředí Production, Staging nebo Development; určuje ho `ASPNETCORE_ENVIRONMENT`
a bez něj platí Production. Staging se chová jako Production, Development je jen pro vývoj. Mimo
Production aplikace prostředí ukazuje podle [SDD-002](sdd-002-vzhled.md). Název prostředí nesou
všechny exportované logy a trasy.

### Verze

`/version` vrací komukoli verzi, commit, jeho datum a datum sestavení. Release nese verzi svého
tagu, jiné publikované sestavení poslední release a počet commitů od něj, například
`1.2.3-edge.4`; lokální sestavení je `0.0.0` a data nezná. Aplikace údaje ukazuje podle
[SDD-002](sdd-002-vzhled.md).

### Více instancí

Image běží v libovolném počtu instancí za jednou proxy nad jednou databází. Každá instance při
startu aplikuje chybějící migrace pod zámkem databáze; instance startující současně na sebe
počkají. Migrace je slučitelná s předchozí verzí aplikace, aby šlo nasazovat po jedné instanci.
Alternativou je vypnutá migrace při startu a samostatný krok nasazení s idempotentním
SQL skriptem. `/health/live` odpovídá až po migracích, `/health/ready` ověřuje spojení
s databází.

## Rozhodnutí

- Tvar: samostatné služby / monolit. Platí monolit; hranice drží projekty a testy vrstvení.
- Hosting frontendu: druhý proces / týž proces. Platí týž proces — same-origin, bez CORS.
- API: minimal API / MVC kontrolery. Platí kontrolery.
- API klient: psaný ručně / generovaný z OpenAPI dokumentu. Platí generovaný.
- Modely: business modely s mapováním na DTO / kontraktní DTO všude. Platí kontraktní DTO.
- Doménová logika: bohaté entity / služby nad schématem. Platí služby v `Business` s čistými
  pravidly v `Domain`.
- Přístup k datům: repozitář pro každou entitu / `DbContext` přímo ve službě. Platí `DbContext`.

## Dopady

—
