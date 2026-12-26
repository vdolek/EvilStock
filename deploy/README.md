# Nasazení

Aplikace běží jako jeden kontejnerový image publikovaný do `ghcr.io/vdolek/evilstock`. Všechen stav
je v PostgreSQL, který součástí image není.

## Image

Sestavuje se z `Dockerfile` v kořeni repozitáře; kontextem sestavení je kořen a řešení leží v `src/`. `.dockerignore` vylučuje vše mimo `src/` kromě `LICENSE.txt`.

- `node:26-alpine` nainstaluje verzi pnpm, kterou jmenuje `packageManager`, vygeneruje klienta API z `src/Api/openapi.json` a sestaví aplikaci v Angularu do `src/EvilStock.Host/wwwroot`. Lint ani testy nespouští; ty běží v CI.
- `sdk:11.0` obnoví závislosti a publikuje `EvilStock.Host` s `OpenApiGenerateDocuments=false`; `wwwroot` bere z fáze Node. Publikace je předkompilovaná (`PublishReadyToRun`) pro Alpine a architekturu, pro kterou se image sestavuje, takže první požadavky po startu nečekají na překlad kódu. `TieredPGO` je vypnuté: profilování by zpomalilo další požadavky po startu.
- `aspnet:11.0-alpine` ho spouští pod neprivilegovaným uživatelem image na portu 8080, s přidaným ICU a `tzdata` a bez invariantní globalizace. Vstupním bodem je `EvilBrains.EvilStock.Host.dll` — assembly přejmenovává `src/Directory.Build.props`.
- `HEALTHCHECK` volá `/health/live` přes `wget` z busyboxu.

Host běží jen z výstupu publikace: manifest statických souborů s komprimovanými variantami vytváří `dotnet publish`.

## Značky v registru

`.github/workflows/Docker.yml` volá `CI.yml` jako znovupoužitelný workflow a sestavuje, jen když projde, takže z commitu, který neprojde lintem, sestavením nebo testy, se nic nepublikuje.

Po publikaci image z `master` nebo z release spustí `.github/workflows/docker-home.yml` workflow `update-app` v `docker-home`, který nasadí `edge` do stagingu a release do produkce. Potřebuje tajemství `DOCKER_HOME_TOKEN`, fine-grained token s oprávněním *Actions: Read and write* jen pro `docker-home`; když chybí nebo vypršel, workflow selže a image zůstane nenasazený, dokud workflow neproběhne znovu, po dalším publikovaném image nebo ručním spuštěním s verzí.

| Spouštěč | Značky |
| --- | --- |
| Push do `master` | `edge`, `master-<sha>` |
| Týdně, v pondělí 03:17 UTC, z `master` bez cache sestavení | `edge` |
| Publikovaný release `v1.2.3` | `1.2.3`, `1.2`, `1`, `latest` |
| Publikovaný prerelease | jen verze, nikdy `latest` |
| Ruční spuštění z jiné větve | název větve |

Týdenní sestavení přináší bezpečnostní aktualizace základních image jen do `edge`; `latest` je dostane s dalším release.

Ruční spuštění z jiné větve dostane název větve, protože prázdný seznam značek nic nepushne a atestace původu by zůstala bez digestu, který má podepsat.

Značka release se přes argument sestavení `VERSION` stává i verzí assembly; každé jiné publikované sestavení je `<poslední release>-edge.<počet commitů od něj>`. `SOURCE_REVISION` a `SOURCE_DATE` nesou commit a jeho datum, `BUILD_DATE` datum sestavení. Sestavení bez argumentů je `0.0.0`. `GET /version` vrací všechny čtyři údaje, komukoli.

Prohlášení o původu je uložené na GitHubu, ne v registru. Ověří ho `gh attestation verify oci://ghcr.io/vdolek/evilstock --repo vdolek/EvilStock`.

## Konfigurace

Nastavení je v `appsettings.json` a přepisují ho proměnné prostředí s předponou `EvilBrains__EvilStock__` (z `:` se stává `__`). Tajemství přicházejí jen z prostředí.

- `ASPNETCORE_ENVIRONMENT` (klíč nejvyšší úrovně, výchozí `Production`) — `Production`, `Staging` nebo `Development`. Mimo `Production` aplikace název prostředí ukazuje přihlášenému uživateli. `Staging` se jinak chová jako `Production`; `Development` je jen pro místní běh: mapuje Scalar, běží bez HSTS a dovolí EF Core logovat hodnoty parametrů.

- `ConnectionString` (bez výchozí hodnoty) — PostgreSQL 18 nebo novější. Role při prvním startu vytvoří tabulky.
- `Database__MigrateOnStartup` (výchozí `true`) — před obsluhou požadavků aplikuje čekající migrace.
- `Hosting__BehindReverseProxy`, `Hosting__KnownProxyNetworks`, `Hosting__HttpsRedirection` — níže.
- `AllowedHosts` (klíč nejvyšší úrovně, výchozí `*`) — hostitelé, na které aplikace odpovídá; každý jiný dostane 400.
- `Auth__Jwt__Key` (bez výchozí hodnoty, tajemství) — nejméně 32 znaků; podepisuje přístupové tokeny. Všechny instance mají stejný klíč; po jeho změně si každé přihlášení obnoví přístupový token při svém dalším požadavku.
- `Auth__Seed__Email`, `Auth__Seed__Password` (bez výchozí hodnoty) — uživatel, kterého start založí, dokud databáze žádného nemá. Heslo má 12 až 128 znaků. Existující uživatel se nikdy nemění; heslo se mění v aplikaci.
- `Auth__Jwt__AccessTokenExpiration`, `Auth__RefreshToken__*`, `Auth__Lockout__*` — doby platnosti přihlášení a zamykání; výchozí hodnoty nese `appsettings.json`.
- `Downloads__Enabled` (výchozí `true`), `Downloads__Interval` (výchozí `01:00:00`, minuta až hodina) — stahování kurzů a cen na pozadí. Každá instance kontroluje každou minutu, poprvé minutu po startu, a stahuje, jakmile od začátku posledního stažení kterékoli instance nebo ručního stažení uplynul interval; advisory lock relace PostgreSQL pustí vždy jen jedno stažení. Pooler spojení před PostgreSQL běží v režimu session.

- `SourceKeys__EncryptionKey` (bez výchozí hodnoty, tajemství) — 32 bajtů v Base64 (`openssl rand -base64 32`); šifruje klíče Trading 212 a NodeReal, které se zadávají v aplikaci v Nastavení → Připojení a ukládají se do databáze. Všechny instance mají stejný klíč. Bez něj se žádný klíč neuloží a ani jeden zdroj se nečte; po jeho změně uložené klíče nejdou přečíst a zadávají se znovu. Host se odmítne spustit, dokud je nastavená `Trading212__ApiKey`, `Trading212__ApiSecret` nebo `Wallets__NodeRealApiKey`.
- Klíč Trading 212 k účtu Invest potřebuje jen oprávnění ke čtení `account`, `history:orders`, `history:dividends`, `history:transactions`, `metadata`, `portfolio` a `pies:read`, nikdy `orders:execute` ani `pies:write`, a je omezený na IP adresu serveru. Vytváří se v aplikaci Trading 212 v Settings → API (Beta).
- `Trading212__BaseUrl` (výchozí `https://live.trading212.com/`, nebo `https://demo.trading212.com/`), `Trading212__AccountName` (výchozí `Invest`), `Trading212__CashPortfolioName` (výchozí `Hotovost`), `Trading212__Interval` (výchozí `01:00:00`, 15 minut až den) — názvy účtu a portfolia, které stažení zakládá, a jak často běží. Každá instance kontroluje každou minutu a stahuje, jakmile od začátku posledního běhu uplynul interval, pod vlastním advisory lockem; ruční stažení začne do minuty.
- Klíč NodeReal, zadaný v Nastavení → Připojení, čte při stahování peněženek adresy sítí Ethereum a BNB Smart Chain; bez něj stažení obě sítě s varováním přeskočí. Požadavky na NodeReal jsou nejméně dvě sekundy od sebe, v mezích bezplatného tarifu.

## Odchozí spojení

Kontejner se připojuje k `https://api.cnb.cz` pro kurzy, `https://www.cnb.cz` pro repo sazbu, `https://data.csu.gov.cz` pro index spotřebitelských cen, `https://query1.finance.yahoo.com` pro ceny, `https://live.trading212.com` pro účet Trading 212 a při stahování peněženek k `https://blockstream.info` (Bitcoin), `https://api.mainnet-beta.solana.com` (Solana), `https://xrplcluster.com` (XRP), `https://eth-mainnet.nodereal.io` (Ethereum) a `https://bsc-mainnet.nodereal.io` (BNB Smart Chain).

## Reverzní proxy

Tři klíče pod `EvilBrains:EvilStock:Hosting` přizpůsobují pipeline tomu, co stojí před aplikací:

- `BehindReverseProxy` (výchozí `false`) volá jako první `UseForwardedHeaders`, které respektuje `X-Forwarded-For` a `X-Forwarded-Proto`, s vyprázdněným `KnownProxies`, s `KnownIPNetworks` nastaveným na `KnownProxyNetworks` a s `ForwardLimit = 1`. Potřebuje `KnownProxyNetworks`; bez něj host nenastartuje.
- `KnownProxyNetworks` (výchozí prázdné) vyjmenovává rozsahy CIDR, například `10.244.0.0/16`. Se zapnutým `BehindReverseProxy` se přeposlané hlavičky respektují jen z adresy v nich. Jako proměnné prostředí jsou jeho položky `EvilBrains__EvilStock__Hosting__KnownProxyNetworks__0`, `__1` a tak dál; jediná hodnota bez indexu zastaví host při startu, stejně jako chybně zapsaný rozsah.
- `HttpsRedirection` (výchozí `true`) vypíná `UseHttpsRedirection` tam, kde přesměrovává už něco před aplikací. `/health/*` je z přesměrování vyňaté v obou případech.

Proxy přeposílá původní hlavičku `Host`; `AllowedHosts` ji vyjmenovává. `X-Forwarded-For` nastaví na adresu spojení, které přijala, nebo tu adresu připojí jako poslední položku, a `X-Forwarded-Proto` přepíše; host bere jen poslední položku, takže hodnota, kterou poslal volající, klienta nikdy neurčí.

## Sondy

- `/health/live` kontroluje jen proces. Odpovídá až po dokončení migrací při startu.
- `/health/ready` kontroluje spojení s databází.

Obě odpovídají `200`, když je vše v pořádku, a jinak `503`, přes prosté HTTP. Sonda posílá `Host: localhost` nebo jiného hostitele z `AllowedHosts`.

## Více instancí

Host nedrží žádný vlastní stav, takže za jednou proxy může proti jedné databázi běžet libovolný počet instancí.

- Každá instance migruje při startu. EF Core drží při migraci zámek v databázi; instance, které startují zároveň, na sebe počkají a ty pozdější už nemají co aplikovat.
- Druhou možností je `Database__MigrateOnStartup=false` na každé instanci a samostatný krok nasazení, který aplikuje idempotentní `database.sql`, publikovaný v CI jako artefakt (`dotnet r generate-sql-script` sestaví týž soubor místně).
- Limity pokusů o přihlášení na adresu klienta (adresa IPv4 nebo IPv6 /64) počítá každá instance zvlášť, takže N instancí dovolí N-krát víc pokusů; zamčení e-mailu pro adresu klienta je společné přes databázi.
- Sondy startup a liveness volají `/health/live`, takže startup sonda počítá s nejpomalejší migrací. Readiness volá `/health/ready`.

## Telemetrie

Logy jdou vždy na konzoli: mimo `Development` jako JSON. Logy a trasy se exportují přes OTLP, jen když je nastavená `OTEL_EXPORTER_OTLP_ENDPOINT`; každé nastavení exportéru přichází ze standardních proměnných `OTEL_*`. Požadavky na `/api/**` se trasují a logují jedním záznamem; stahování na pozadí se trasuje od svého začátku. Název služby je `evilstock`; `deployment.environment.name` každého exportovaného logu a trasy nese prostředí ASP.NET Core; konzole ho vypíše jednou, při startu.

Pro Seq:

```
OTEL_EXPORTER_OTLP_ENDPOINT=https://<seq>/ingest/otlp
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
OTEL_EXPORTER_OTLP_HEADERS=X-Seq-ApiKey=<key>
```

## Stack Compose

`docker-compose.yml` spouští aplikaci; proměnné drží `.env` vedle něj (je v `.gitignore`, klíče dokumentuje `.env.example`).

Databáze součástí stacku není — `EVILSTOCK_CONNECTION_STRING` míří na existující PostgreSQL.

`EVILSTOCK_ENVIRONMENT` je prostředí, bez nastavení `Production`; stack stagingu nastaví `Staging` a na Docker hostu, kde běží jiný stack, i vlastní `COMPOSE_PROJECT_NAME`, například `evilstock-staging`, bez kterého ten stack nahradí.

Služba je publikovaná přes prosté HTTP pro reverzní proxy, která ukončuje TLS, a proto nastavuje `BehindReverseProxy=true` a `HttpsRedirection=false`. `EVILSTOCK_HOST` je veřejné jméno hostitele; stack nastaví `AllowedHosts` na něj a na `localhost`, který volá health check kontejneru. Port je publikovaný na všech rozhraních (`EVILSTOCK_PORT` volí port hostitele) pro proxy na jiném stroji. `EVILSTOCK_PROXY_NETWORK` (povinná) je jediná položka `KnownProxyNetworks`: rozsah, ze kterého se proxy připojuje, například její adresa s `/32`. Přeposlané hlavičky z každé jiné adresy se ignorují, takže volající, který se k portu dostane přímo, vidí vlastní adresu a schéma. Se špatným rozsahem aplikace vidí jako klienta proxy. Vše, co se dostane k portu, se dostane ke službě přes prosté HTTP; publikované porty Dockeru obcházejí `ufw` i `firewalld`, takže je na proxy omezí jen pravidlo v `DOCKER-USER`. Proměnné `OTEL_EXPORTER_OTLP_*` se předávají do kontejneru.

```
cp .env.example .env   # pak doplňte jméno hostitele, rozsah proxy a připojovací řetězec
docker compose up -d
```

## Místní stack aplikace

`docker-compose.local.yml` (název projektu `evilstock-local`) sestaví image z repozitáře a spustí vedle něj vlastní PostgreSQL. Celý příkaz je `dotnet r run-docker` ze složky `src/`.

```
docker compose -f deploy/docker-compose.local.yml up --build
```

Aplikace odpovídá na `http://localhost:8080` (`EVILSTOCK_PORT` volí jiný port hostitele). Běží jako `Development`, které mapuje Scalar na `/scalar`, přes prosté HTTP s vypnutým `HttpsRedirection`. Image žádný `appsettings.Development.json` nenese; stack ho připojuje ze `src/EvilStock.Host/`. Databáze nepublikuje žádný port a datový adresář má v `tmpfs`: přihlašovací údaje jsou konstantní a data zaniknou s kontejnerem.

## Místní vývojová databáze

`docker-compose.dev.yml` je samostatný stack (název projektu `evilstock-dev`), který spouští jen PostgreSQL, na `127.0.0.1:5433` s údaji, na které už míří `src/EvilStock.Host/appsettings.Development.json`. Je pro vývoj a e2e testy, nikdy pro nasazení: heslo je konstanta a datový adresář je `tmpfs`, takže `down` data smaže.

```
docker compose -f deploy/docker-compose.dev.yml up -d --wait
```

`--wait` skončí, jakmile projde health check.

Profil `telemetry` přidá Aspire Dashboard jako místního příjemce OTLP, rozhraní na `http://localhost:18888`, OTLP na `127.0.0.1:4317` (gRPC) a `4318` (HTTP):

```
docker compose -f deploy/docker-compose.dev.yml --profile telemetry up -d --wait
```

Host do něj exportuje, když se spustí s `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317`.
