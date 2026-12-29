# Společná ADR

Rejstřík generuje skript. Společná ADR se needitují tady, mění se ve společném základu.

## Platná

| ADR | Rozhodnutí | Oblast | Datum | Stav | Platí pro |
| --- | --- | --- | --- | --- | --- |
| [SHR-0001](SHR-0001-jazyk-a-styl-textu.md) | Dokumentace je česky, kód a historie gitu anglicky, texty na GitHubu dvojjazyčně | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí | `all` |
| [SHR-0002](SHR-0002-pull-requesty-review-a-slucovani.md) | Změna jde pull requestem po review od AI a slučuje ji vlastník | Práce s AI | 2026-12-26 | Platí | `all` |
| [SHR-0003](SHR-0003-plan-kresba-a-rada-pull-requestu.md) | Větší změna má schválený plán a kresbu, jde řadou pull requestů a opravy patří do původních commitů | Práce s AI | 2026-12-26 | Platí | `deployed-app`, `typescript` |
| [SHR-0004](SHR-0004-stitky-stavu-pull-requestu.md) | Stav práce AI na pull requestu a issue nese jeden štítek a udržuje ho workflow | Práce s AI | 2026-12-26 | Platí | `all` |
| [SHR-0005](SHR-0005-instrukce-pro-ai.md) | Instrukce pro AI jsou krátká pravidla v repozitáři a mění je jen vlastník | Práce s AI | 2026-12-26 | Platí | `deployed-app`, `typescript` |
| [SHR-0006](SHR-0006-zaznamy-rozhodnuti.md) | Významná rozhodnutí se zapisují jako ADR se stejnou šablonou a pravidly | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí | `all` |
| [SHR-0007](SHR-0007-ci-a-zavislosti.md) | CI má nejmenší oprávnění a akce připnuté na commit, závislosti se instalují ze zámku | CI, verze a závislosti | 2026-12-26 | Platí | `deployed-app`, `typescript` |
| [SHR-0008](SHR-0008-image-verze-a-vydani.md) | Aplikace je jeden image, verzi určuje tag vydání a edge se týdně sestavuje znovu | CI, verze a závislosti | 2026-12-26 | Platí | `deployed-app` |
| [SHR-0009](SHR-0009-produkce-a-staging.md) | Aplikace má produkci a staging a nasazuje se sama; schválením produkce je vydání | Nasazení a provoz | 2026-12-26 | Platí | `deployed-app` |
| [SHR-0010](SHR-0010-verejne-repozitare-bez-licence.md) | Repozitáře aplikací jsou veřejné ke čtení, bez licence k užití a bez skutečných dat | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí | `deployed-app`, `typescript` |
| [SHR-0011](SHR-0011-kod-a-testy.md) | Čitelný kód má přednost před obranným a testuje se jen to, co hlídá skutečnou chybu | Testování a kvalita | 2026-12-26 | Platí | `deployed-app`, `typescript` |
| [SHR-0012](SHR-0012-telemetrie-otlp.md) | Aplikace se serverem posílá logy a trasy přes OTLP | Telemetrie | 2026-12-26 | Platí | `dotnet` |
| [SHR-0013](SHR-0013-zranitelnosti-a-klice.md) | Zranitelnosti hlídá GitHub, klíče se mění jen při úniku nebo vypršení | Bezpečnost a přihlášení | 2026-12-26 | Platí | `all` |
| [SHR-0014](SHR-0014-navrat-verze-a-dohled.md) | Návrat ke starší verzi po migraci ani dohled se předem neřeší | Nasazení a provoz | 2026-12-26 | Platí | `deployed-app` |
| [SHR-0015](SHR-0015-predkompilovany-image-dotnet.md) | Image .NET aplikace nese předkompilovaný kód | Nasazení a provoz | 2026-12-26 | Platí | `dotnet` |
| [SHR-0016](SHR-0016-podporovane-prohlizece.md) | Podporují se poslední verze Chrome, Edge a Safari, přístupnost se neřeší | Frontend a UI | 2026-12-26 | Platí | `web-ui` |
| [SHR-0017](SHR-0017-co-se-loguje.md) | .NET aplikace loguje jeden záznam na požadavek a výsledky, nikdy obsah | Telemetrie | 2026-12-26 | Platí | `dotnet` |
| [SHR-0018](SHR-0018-bezpecnostni-hlavicky.md) | Aplikace posílají stejné a co nejpřísnější bezpečnostní hlavičky | Bezpečnost a přihlášení | 2026-12-27 | Platí | `deployed-app` |
| [SHR-0019](SHR-0019-delka-instrukci.md) | Délku instrukcí hlídá volný limit na soubor a otázka při review | Práce s AI | 2026-12-27 | Platí | `deployed-app`, `typescript` |
| [SHR-0020](SHR-0020-enumerace-je-text.md) | S enumerací se vždy pracuje jako s textem | Data | 2026-12-27 | Platí | `dotnet` |
| [SHR-0021](SHR-0021-prohlizec-pro-ai.md) | AI zkouší v prohlížeči přes rozšíření Claude in Chrome | Práce s AI | 2026-12-27 | Platí | `all` |
| [SHR-0022](SHR-0022-lint-a-format-typescriptu.md) | Vlastní TypeScript kontroluje ESLint a Prettier, i v CI | Testování a kvalita | 2026-12-27 | Platí | `typescript` |
| [SHR-0023](SHR-0023-presne-verze-balicku.md) | Balíčky npm mají přesné verze a repozitáře stejný Node.js i pnpm | CI, verze a závislosti | 2026-12-27 | Platí | `typescript` |
| [SHR-0024](SHR-0024-zakaz-vyhledavacu.md) | Aplikace zakazují indexování všem vyhledávačům | Bezpečnost a přihlášení | 2026-12-27 | Platí | `deployed-app` |
| [SHR-0025](SHR-0025-snimky-pred-a-po.md) | Popis pull requestu končí tabulkou snímků před změnou a po ní | Práce s AI | 2026-12-27 | Platí | `web-ui` |
| [SHR-0026](SHR-0026-okno-pro-necekane-chyby.md) | Nečekaná chyba otevře okno s popisem a podrobnostmi ke zkopírování | Frontend a UI | 2026-12-27 | Platí | `deployed-app` |
| [SHR-0027](SHR-0027-token-nasazeni-v-prostredi.md) | Token nasazení je secret prostředí `docker-home`, které smí použít jen větev `master` | Bezpečnost a přihlášení | 2026-12-28 | Platí | `deployed-app` |
| [SHR-0028](SHR-0028-pripnute-zakladni-image.md) | Základní image jsou připnuté na tag a digest; obojí posouvá Renovate | CI, verze a závislosti | 2026-12-28 | Platí | `deployed-app` |
| [SHR-0029](SHR-0029-komprese-odpovedi-api.md) | Odpovědi API se komprimují; odpověď s tajemstvím ne | Bezpečnost a přihlášení | 2026-12-21 | Platí | `web-api` |
| [SHR-0031](SHR-0031-frontend-v-angularu.md) | Frontend v Angularu je bez zón se samostatnými komponentami a signály | Architektura | 2026-12-07 | Platí | `angular` |
| [SHR-0033](SHR-0033-vlastni-komponenty.md) | Obrazovka se skládá z vlastních komponent bez cizího vzhledu | Frontend a UI | 2026-09-17 | Platí | `web-ui` |
| [SHR-0034](SHR-0034-generovany-klient-api.md) | Frontend volá API klientem generovaným při sestavení | API a integrace | 2026-07-30 | Platí | `web-api` |
| [SHR-0035](SHR-0035-knihovny-prohlizece-z-npm.md) | Knihovny a písma prohlížeče jsou z npm a nic se nenačítá z cizího serveru | Frontend a UI | 2026-11-05 | Platí | `web-ui` |
| [SHR-0036](SHR-0036-vyber-knihoven-nastroju-a-image.md) | Knihovna, nástroj i image třetí strany je udržovaný a široce používaný | CI, verze a závislosti | 2026-12-28 | Platí | `all` |
| [SHR-0037](SHR-0037-notifikace-po-delsi-praci.md) | Po delší práci pošle agent vlastníkovi jednu notifikaci na telefon | Práce s AI | 2026-12-28 | Platí | `all` |
| [SHR-0039](SHR-0039-obecne-zmeny-pres-evilbrains.md) | Obecnou změnu podřízený projekt navrhne EvilBrains a sám ji nezavádí | Práce s AI | 2026-12-28 | Platí | `all` |
| [SHR-0040](SHR-0040-renovate.md) | Závislosti posouvá Renovate a drobné aktualizace se po úspěšné CI slučují samy | CI, verze a závislosti | 2026-12-28 | Platí | `deployed-app`, `typescript` |
| [SHR-0041](SHR-0041-kdy-se-otevre-aktualizace.md) | Aktualizace čeká den od vydání a nová hlavní verze jazyka nebo frameworku na zaškrtnutí | CI, verze a závislosti | 2026-12-29 | Platí | `deployed-app`, `typescript` |

## Zrušená a nahrazená

| ADR | Rozhodnutí | Oblast | Datum | Stav | Platí pro |
| --- | --- | --- | --- | --- | --- |
| [SHR-0038](superseded/SHR-0038-prohlizece-a-pristupnost.md) | Podporují se poslední verze Chrome, Edge a Safari a základ přístupnosti | Frontend a UI | 2026-12-26 | Nahrazeno SHR-0016 | `web-ui` |
