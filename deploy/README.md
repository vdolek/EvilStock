# Nasazení

Aplikace běží jako jeden image publikovaný do `ghcr.io/vdolek/evilstock`. Všechen stav
je v PostgreSQL, který součástí image není.

## Image

Sestavuje se z `Dockerfile` v kořeni repozitáře; kontextem sestavení je kořen a řešení leží v `src/`. `.dockerignore` vylučuje vše mimo `src/` kromě `LICENSE.txt`.

- `node:26-alpine` nainstaluje verzi pnpm, kterou jmenuje `packageManager`, vygeneruje klienta API z `src/Api/openapi.json` a sestaví aplikaci v Angularu do `src/EvilStock.Host/wwwroot`. Lint ani testy nespouští; ty běží v CI.
- `sdk:11.0` obnoví závislosti a publikuje `EvilStock.Host` s `OpenApiGenerateDocuments=false`; `wwwroot` bere z fáze Node. Publikace je předkompilovaná (`PublishReadyToRun` v `EvilStock.Host.csproj`) pro Alpine a architekturu, pro kterou se image sestavuje, takže první požadavky po startu nečekají na překlad kódu. `TieredPGO` je vypnuté: profilování by zpomalilo další požadavky po startu.
- `aspnet:11.0-alpine` ho spouští pod neprivilegovaným uživatelem image na portu 8080, s přidaným ICU a `tzdata` a bez invariantní globalizace. Vstupním bodem je `EvilBrains.EvilStock.Host.dll` — assembly přejmenovává `src/Directory.Build.props`.
- `HEALTHCHECK` volá `/health/live` přes `wget` z busyboxu, mimo proxy z `http_proxy`.

Host běží jen z výstupu publikace: manifest statických souborů s komprimovanými variantami vytváří `dotnet publish`.

## Tagy v registru

`.github/workflows/Docker.yml` volá `CI.yml` jako znovupoužitelný workflow a sestavuje, jen když projde, takže z commitu, který neprojde lintem, sestavením nebo testy, se nic nepublikuje.

Po publikaci image z `master` nebo z release spustí `.github/workflows/docker-home.yml` workflow `update-app` v `docker-home`, který nasadí `edge` do stagingu a release do produkce. Potřebuje tajemství `DOCKER_HOME_TOKEN` v prostředí `docker-home` ([níže](#docker_home_token)), fine-grained token s oprávněním *Actions: Read and write* jen pro `docker-home`; když chybí nebo vypršel, workflow selže a image zůstane nenasazený, dokud workflow neproběhne znovu, po dalším publikovaném image nebo ručním spuštěním s verzí.

| Spouštěč | Tagy |
| --- | --- |
| Push do `master`, který mění i něco mimo `docs/adr/` | `edge`, `master-<sha>` |
| Týdně, v pondělí 03:17 UTC, z `master` bez cache sestavení | `edge` |
| Publikovaný release `v1.2.3` | `1.2.3`, `1.2`, `1`, `latest` |
| Publikovaný prerelease | jen verze, nikdy `latest` |
| Ruční spuštění z jiné větve | název větve |

Týdenní sestavení přináší do `edge` aktualizace balíčků, které poslední fáze instaluje přes `apk add`; `latest` je dostane s dalším release. Základní image jsou v `Dockerfile` připnuté na digest a posouvá je až sloučený pull request od Renovate. `global.json` a image SDK jsou ve skupině *.NET SDK*, takže je Renovate posouvá jedním pull requestem; `global.json` do něj přidá až po třech dnech od vydání. Pull request, který zvedá `src/global.json` nad SDK v image, neprojde CI, a image s novou hlavní verzí SDK projde až spolu s `global.json` ([SHR-0028](../docs/adr/shared/SHR-0028-pripnute-zakladni-image.md), [SHR-0040](../docs/adr/shared/SHR-0040-renovate.md)).

Ruční spuštění z jiné větve dostane název větve, protože prázdný seznam tagů nic nepushne a attestation původu by zůstala bez digestu, který má podepsat.

Tag release se přes argument sestavení `VERSION` stává i verzí assembly; každé jiné publikované sestavení je `<poslední release>-edge.<počet commitů od něj>`. `SOURCE_REVISION` a `SOURCE_DATE` nesou commit a jeho datum, `BUILD_DATE` datum sestavení. Sestavení bez argumentů je `0.0.0`. `GET /version` vrací všechny čtyři údaje, komukoli.

Attestation původu je uložená na GitHubu, ne v registru. Ověří ho `gh attestation verify oci://ghcr.io/vdolek/evilstock --repo vdolek/EvilStock`.

## Konfigurace

Nastavení je v `appsettings.json` a přepisují ho proměnné prostředí s předponou `EvilBrains__EvilStock__` (z `:` se stává `__`). Tajemství přicházejí jen z prostředí.

- `ASPNETCORE_ENVIRONMENT` (klíč nejvyšší úrovně, výchozí `Production`) — `Production`, `Staging` nebo `Development`. Mimo `Production` aplikace název prostředí ukazuje přihlášenému uživateli. `Staging` se jinak chová jako `Production`; `Development` je jen pro lokální běh: mapuje Scalar a dovolí EF Core logovat hodnoty parametrů.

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

## Výměna klíčů a tokenů

Klíč se mění při podezření na únik nebo při vypršení ([SHR-0013](../docs/adr/shared/SHR-0013-zranitelnosti-a-klice.md)). Po úniku se starý nejdřív zneplatní, i když se tím zdroj do zadání nového zastaví; při vypršení se nejdřív nasadí nový. Proměnnou prostředí načte až nový start (`docker compose up -d`) a všechny instance ji mění najednou.

### Šifrovací klíč zdrojů

`EVILSTOCK_SOURCE_KEYS_ENCRYPTION_KEY`. Aplikace uložené klíče na nový nepřešifruje. Po výměně nejdou přečíst klíče Trading 212 a NodeReal ani veřejný klíč Bitcoinu, u každého uživatele, a přestane se stahovat Trading 212, Ethereum, BNB Smart Chain a Bitcoin. Stažené transakce a ostatní data zůstanou.

1. Připravte si klíč i tajný klíč Trading 212, klíč NodeReal a veřejný klíč účtu Bitcoin. Klíče Trading 212 a NodeReal aplikace neukáže, veřejný klíč Bitcoinu po výměně také ne.
2. Po úniku nejdřív vytvořte nové klíče Trading 212 a NodeReal a staré u služeb zrušte: starý šifrovací klíč je otevře v každé záloze databáze. Veřejný klíč Bitcoinu zrušit nejde.
3. Vytvořte nový šifrovací klíč (`openssl rand -base64 32`), nastavte ho a aplikaci spusťte znovu. Hodnota, která není 32 bajtů v Base64, start zastaví.
4. V Nastavení → Připojení zadejte přes *Změnit klíč* oba klíče znovu.
5. V Nastavení → Adresy peněženky smažte nečitelný řádek Bitcoinu a veřejný klíč přidejte znovu. Dokud nečitelný řádek zůstává, Bitcoin se u toho účtu nečte, ani když je nový klíč přidaný. Další stažení přečte celou historii a známé transakce nezdvojí.

Než se klíče zadají znovu, vrátí návrat k původnímu šifrovacímu klíči vše do původního stavu.

### Podpisový klíč tokenů

`EVILSTOCK_JWT_KEY`. Nastavte nový (`openssl rand -base64 48`) a aplikaci spusťte znovu. Přístupové tokeny přestanou platit a prohlížeč si při dalším požadavku vyzvedne nový; přihlášení ani uložená data se neztratí. Instance s různými klíči si tokeny navzájem odmítají.

### Heslo databáze

Součást `EVILSTOCK_CONNECTION_STRING`. Změňte heslo role v PostgreSQL (`\password <role>` v `psql`), upravte připojovací řetězec a aplikaci spusťte znovu. Mezi změnou hesla a startem nejde otevřít nové spojení s databází: požadavky mohou selhávat a `/health/ready` vracet `503`.

### Klíč Trading 212

V Trading 212 vytvořte nový klíč se stejnými oprávněními a omezením na IP adresu, zadejte ho v Nastavení → Připojení přes *Změnit klíč* a starý zrušte. Aplikace nový klíč před uložením ověří. S neplatným klíčem se účet nestahuje.

### Klíč NodeReal

Stejně: nový klíč na webu NodeReal, *Změnit klíč*, zrušit starý. S neplatným klíčem se nestahuje Ethereum a BNB Smart Chain; ostatní sítě ano.

### `DOCKER_HOME_TOKEN`

Token je tajemství prostředí `docker-home` tohoto repozitáře (Settings → Environments → docker-home). Prostředí zakládá vlastník ručně a povoluje v něm jen větev `master` (Deployment branches and tags → Selected branches and tags → `master`). Tajemství repozitáře stejného jména existovat nesmí: přečetl by ho workflow z kterékoli větve ([SHR-0027](../docs/adr/shared/SHR-0027-token-nasazeni-v-prostredi.md)).

Vytvořte nový fine-grained token se stejným oprávněním, uložte ho v prostředí `docker-home` a starý zrušte. S neplatným tokenem se image publikuje, ale nenasadí. Image, který mezitím nasazený nebyl, nasadí ruční spuštění workflow *Update docker-home* z větve `master` s verzí.

### `AUTOMERGE_APP_PRIVATE_KEY`

Privátní klíč GitHub App, přes kterou workflow `Renovate merge` slučuje pull requesty. Je to secret prostředí `automerge` a vedle něj je variable `AUTOMERGE_APP_CLIENT_ID`. Prostředí povoluje jen větev `master`.

V nastavení App vygenerujte nový klíč (_Generate a private key_), nahraďte jím secret v každém prostředí `automerge`, které App používá, a starý klíč zrušte. Při úniku zrušte starý hned po vygenerování nového, až potom měňte secrety. Dokud secret neplatí, pull requesty od Renovate se samy neslučují.

### Klíč telemetrie

Součást `OTEL_EXPORTER_OTLP_HEADERS`. Vytvořte nový klíč u příjemce, nastavte ho, aplikaci spusťte znovu a starý zrušte. S neplatným klíčem se logy a trasy neexportují; logy zůstávají na konzoli a aplikace běží dál.

### Přihlašovací heslo

Mění se v aplikaci v Nastavení → Účet a ukončí přihlášení na ostatních zařízeních. Změna `EVILSTOCK_SEED_PASSWORD` se existujícího uživatele netýká.

Zapomenuté heslo aplikace neobnoví; mění se v databázi. Hash vznikne mimo repozitář, protože jeho analyzátory sestavení skriptu zastaví. Potřebuje .NET SDK. Nové heslo má 12 až 128 znaků; zadá se bez opisu na obrazovku a do historie shellu se nedostane:

```
cat > hash.cs <<'X'
#:sdk Microsoft.NET.Sdk.Web
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
Console.WriteLine(new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 })).HashPassword(null!, Console.ReadLine()!));
X
read -rs password && printf '%s\n' "$password" | dotnet run hash.cs; unset password
```

Vzniklý hash zapište v `psql`:

```sql
BEGIN;
UPDATE "Users" SET "PasswordHash" = '<hash>' WHERE "Email" = '<e-mail malými písmeny>';
UPDATE "RefreshTokens" SET "RevokedAt" = now() WHERE "RevokedAt" IS NULL
  AND "UserId" = (SELECT "Id" FROM "Users" WHERE "Email" = '<e-mail malými písmeny>');
DELETE FROM "KnownDevices"
  WHERE "UserId" = (SELECT "Id" FROM "Users" WHERE "Email" = '<e-mail malými písmeny>');
COMMIT;
```

Druhý a třetí příkaz odhlásí uživatele na všech zařízeních, nejpozději do 15 minut, až vyprší přístupový token, a zapomene známé prohlížeče.

## Odchozí spojení

Kontejner se připojuje k `https://api.cnb.cz` pro kurzy, `https://www.cnb.cz` pro repo sazbu, `https://data.csu.gov.cz` pro index spotřebitelských cen, `https://query1.finance.yahoo.com` pro ceny, `https://live.trading212.com` pro účet Trading 212 a při stahování peněženek k `https://blockstream.info` (Bitcoin), `https://api.mainnet-beta.solana.com` (Solana), `https://xrplcluster.com` (XRP), `https://eth-mainnet.nodereal.io` (Ethereum) a `https://bsc-mainnet.nodereal.io` (BNB Smart Chain).

## Reverzní proxy

Tři klíče pod `EvilBrains:EvilStock:Hosting` přizpůsobují pipeline tomu, co stojí před aplikací:

- `BehindReverseProxy` (výchozí `false`) volá jako první `UseForwardedHeaders`, které respektuje `X-Forwarded-For` a `X-Forwarded-Proto`, s vyprázdněným `KnownProxies`, s `KnownIPNetworks` nastaveným na `KnownProxyNetworks` a s `ForwardLimit = 1`. Potřebuje `KnownProxyNetworks`; bez něj host nenastartuje.
- `KnownProxyNetworks` (výchozí prázdné) vyjmenovává rozsahy CIDR, například `10.244.0.0/16`. Se zapnutým `BehindReverseProxy` se přeposlané hlavičky respektují jen z adresy v nich. Jako proměnné prostředí jsou jeho položky `EvilBrains__EvilStock__Hosting__KnownProxyNetworks__0`, `__1` a tak dál; jediná hodnota bez indexu zastaví host při startu, stejně jako chybně zapsaný rozsah.
- `HttpsRedirection` (výchozí `true`) vypíná `UseHttpsRedirection` tam, kde přesměrovává už něco před aplikací. `/health/*` je z přesměrování vyňaté v obou případech.

Proxy přeposílá původní hlavičku `Host`; `AllowedHosts` ji vyjmenovává. `X-Forwarded-For` nastaví na adresu spojení, které přijala, nebo tu adresu připojí jako poslední položku, a `X-Forwarded-Proto` přepíše; host bere jen poslední položku, takže hodnota, kterou poslal volající, klienta nikdy neurčí.

`Strict-Transport-Security` posílá proxy; host ho neposílá.

## Sondy

- `/health/live` kontroluje jen proces. Odpovídá až po dokončení migrací při startu.
- `/health/ready` kontroluje spojení s databází.

Obě odpovídají `200`, když je vše v pořádku, a jinak `503`, přes prosté HTTP. Sonda posílá `Host: localhost` nebo jiného hostitele z `AllowedHosts`.

## Více instancí

Host nedrží žádný vlastní stav, takže za jednou proxy může proti jedné databázi běžet libovolný počet instancí.

- Při nasazení po jedné instanci chvíli běží nová i předchozí verze. Migrace jsou slučitelné jen s bezprostředně předchozí verzí ([ES-0038](../docs/adr/ES-0038-migrace-slucitelna-s-predchozi-verzi.md)), takže při přeskočení vydání předchozí instance skončí dřív, než nastartuje nová. Vydání do 0.4.0 včetně slučitelnost nezaručují.
- Stránka a její skripty musí přijít ze stejné verze, proxy proto drží prohlížeč u jedné instance (sticky cookie).
- Každá instance migruje při startu. EF Core drží při migraci zámek v databázi; instance, které startují zároveň, na sebe počkají a ty pozdější už nemají co aplikovat.
- Druhou možností je `Database__MigrateOnStartup=false` na každé instanci a samostatný krok nasazení, který aplikuje idempotentní `database.sql`, publikovaný v CI jako artefakt (`dotnet r generate-sql-script` sestaví týž soubor lokálně).
- Limity pokusů o přihlášení na adresu klienta (adresa IPv4 nebo IPv6 /64) počítá každá instance zvlášť, takže N instancí dovolí N-krát víc pokusů; zamčení e-mailu pro adresu klienta je společné přes databázi.
- Sondy startup a liveness volají `/health/live`, takže startup sonda počítá s nejpomalejší migrací. Readiness volá `/health/ready`.

## Telemetrie

Logy jdou vždy na konzoli: mimo `Development` jako JSON, s časem v UTC. Logy a trasy se exportují přes OTLP, jen když je nastavená `OTEL_EXPORTER_OTLP_ENDPOINT`; každé nastavení exportéru přichází ze standardních proměnných `OTEL_*`. Požadavky na `/api/**` se trasují a logují jedním záznamem, i když volající svou trasu označil jako nevzorkovanou; odpověď 5xx mimo `/api/**` má záznam také; stahování na pozadí se trasuje od svého začátku. Název služby je `evilstock`; `deployment.environment.name` každého exportovaného logu a trasy nese prostředí ASP.NET Core; konzole ho vypíše jednou, při startu. `host.name` je název stroje, v kontejneru jeho hostname, a rozlišuje instance.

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

## Lokální stack aplikace

`docker-compose.local.yml` (název projektu `evilstock-local`) sestaví image z repozitáře a spustí vedle něj vlastní PostgreSQL. Celý příkaz je `dotnet r run-docker` ze složky `src/`.

```
docker compose -f deploy/docker-compose.local.yml up --build
```

Aplikace odpovídá na `http://localhost:8080` (`EVILSTOCK_PORT` volí jiný port hostitele). Běží jako `Development`, které mapuje Scalar na `/scalar`, přes prosté HTTP s vypnutým `HttpsRedirection`. Image žádný `appsettings.Development.json` nenese; stack ho připojuje ze `src/EvilStock.Host/`. Databáze nepublikuje žádný port a datový adresář má v `tmpfs`: přihlašovací údaje jsou konstantní a data zaniknou s kontejnerem.

## Lokální vývojová databáze

`docker-compose.dev.yml` je samostatný stack (název projektu `evilstock-dev`), který spouští jen PostgreSQL, na `127.0.0.1:5433` s údaji, na které už míří `src/EvilStock.Host/appsettings.Development.json`. Je pro vývoj a e2e testy, nikdy pro nasazení: heslo je konstanta a datový adresář je `tmpfs`, takže `down` data smaže.

```
docker compose -f deploy/docker-compose.dev.yml up -d --wait
```

`--wait` skončí, jakmile projde health check.

Profil `telemetry` přidá Aspire Dashboard jako lokálního příjemce OTLP, rozhraní na `http://localhost:18888`, OTLP na `127.0.0.1:4317` (gRPC) a `4318` (HTTP):

```
docker compose -f deploy/docker-compose.dev.yml --profile telemetry up -d --wait
```

Host do něj exportuje, když se spustí s `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317`.
