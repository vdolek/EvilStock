# ADR — záznamy rozhodnutí

ADR (architecture decision record) zapisuje jedno významné rozhodnutí: co platí, proč a z čeho se
vybíralo. Co už říká jiný dokument nebo pravidlo, neopisuje a odkazuje na to.

## Pravidla

- Významné je rozhodnutí, které určuje tvar aplikace nebo způsob práce a jehož změna by se dotkla
  víc míst než jednoho souboru.
- Nové nebo změněné významné rozhodnutí má ADR ve stejném pull requestu jako změna sama.
- ADR vzniká ze šablony [0000-sablona.md](0000-sablona.md) a píše se česky.
- Vlastní ADR je `ZKR-NNNN-slug.md`, kde `ZKR` je zkratka repozitáře a slug je bez diakritiky.
  Číslo se píše s pomlčkou.
- Čísla jdou od 0001 v jedné řadě pro platná i zrušená ADR. Číslo se nemění a znovu nepoužívá.
- Změněné rozhodnutí je nové ADR a původní dostane stav `Nahrazeno ZKR-NNNN`. Rozhodnutí, které
  přestalo platit bez náhrady, dostane stav `Zrušeno`. Upřesnění, které rozhodnutí nemění, se zapíše
  do stávajícího ADR.
- Nahrazené nebo zrušené ADR se přesune do `superseded/`. Mění se v něm jen stav v hlavičce a odkazy.
  V rejstříku stojí v oddílu `Zrušená a nahrazená` pod platnými.
- Platné ADR říká jen to, co platí. Co bylo zrušeno nebo rozhodnuto jinak, v něm zůstane jednou větou
  ve *Zvažovaných alternativách*.
- Když nové ADR nahradí jen část staršího, dotčený bod se ze staršího odstraní.
- ADR říká jen to, co je známé. Co známé není, tak označí.
- Vlastní ADR mluví jen o tomto repozitáři. ADR neobsahuje osobní údaje ani tajemství, příklady jsou
  smyšlené.

## Společná ADR

- Složka [shared/](shared/README.md) drží společná ADR `SHR-NNNN-slug.md` s vlastní řadou čísel;
  nahrazená a zrušená jsou v `shared/superseded/`.
- Mění se jen ve společném základu. Kopie se needituje.
- Společné ADR má pod nadpisem poznámku, že se needituje, a pole **Platí pro** se štítky.
- Repozitář s kopií má v `tags.json` štítky, které odebírá, a dostává každé společné ADR, které má
  aspoň jeden z nich.

## Pole

- **Datum rozhodnutí** je den, kdy rozhodnutí vstoupilo do větve `master`.
- **Oblast** je jedna z oblastí níže.
- **Důvod** říká, odkud je důvod rozhodnutí:
  - `doložený`: je zapsaný ve zdrojích ADR;
  - `potvrzený vlastníkem`: řekl ho nebo potvrdil vlastník a v repozitáři jinde není;
  - `odvozený`: nikde zapsaný není. ADR ho odvozuje z kódu a souvislostí a označuje to.

## Oblasti

Oblast určuje téma rozhodnutí, ne místo, kde se projeví:

- Produkt a rozsah: k čemu aplikace je a co nedělá
- Architektura: vrstvy, procesy, stack
- Data: schéma, úložiště, enumerace, export
- API a integrace: smlouva API, vnější zdroje
- Frontend a UI: vzhled, ovládání, podporované prohlížeče, hlášení chyb
- Bezpečnost a přihlášení: přihlášení, hlavičky, vyhledávače, tajemství, výměna klíčů, zranitelnosti
- Testování a kvalita: rozsah testů, styl kódu, lint
- CI, verze a závislosti: brána CI, oprávnění workflow, číslování a publikace image, balíčky
- Nasazení a provoz: image, proxy, prostředí, dohled
- Telemetrie: logy a trasy
- Práce s AI: pull requesty, review, štítky, plán, kresba, snímky, instrukce
- Dokumentace a pravidla repozitáře: ADR, jazyk, veřejnost repozitáře

## Rejstřík

| ADR | Rozhodnutí | Oblast | Datum | Stav |
| --- | --- | --- | --- | --- |
| [ES-0001](ES-0001-osobni-evidence-investic.md) | EvilStock je osobní evidence investic bez registrace a správy uživatelů | Produkt a rozsah | 2026-12-08 | Platí |
| [ES-0002](ES-0002-koruny-dny-a-vazene-vynosy.md) | Celek se vede v korunách po dnech a výnos se měří dvěma váženými výnosy | Produkt a rozsah | 2026-12-08 | Platí |
| [ES-0003](ES-0003-zdroje-dat-bez-napodobeni-prihlaseni.md) | Data přicházejí stažením, exportem nebo ručním zápisem, nikdy napodobením přihlášení | API a integrace | 2026-12-08 | Platí |
| [ES-0004](ES-0004-dane-jako-podklad.md) | Daně jsou podklad k přiznání s párováním FIFO po účtech | Produkt a rozsah | 2026-12-18 | Platí |
| [ES-0005](ES-0005-jeden-proces-a-jeden-origin.md) | Jeden proces slouží API i frontend ze stejného originu | Architektura | 2026-12-07 | Platí |
| [ES-0006](ES-0006-vrstvy-a-kontraktni-dto.md) | Vrstvy mají jeden směr závislostí a kontraktní DTO bez mapovací vrstvy | Architektura | 2026-12-07 | Platí |
| [ES-0007](ES-0007-stav-jen-v-postgresql.md) | Stav drží jen PostgreSQL a aplikace běží v libovolném počtu instancí | Architektura | 2026-12-07 | Platí |
| [ES-0008](ES-0008-prace-na-pozadi-se-zamkem-v-databazi.md) | Práce na pozadí běží ve vlastní službě v procesu se zámkem v databázi | Architektura | 2026-12-09 | Platí |
| [ES-0009](ES-0009-stav-se-pocita-pri-dotazu.md) | Ukládají se jen transakce a ceny a stav se počítá při dotazu | Data | 2026-12-08 | Platí |
| [ES-0010](ES-0010-konvence-schematu.md) | Schéma drží jednotné konvence a enumerace jsou nativní typy PostgreSQL | Data | 2026-12-07 | Platí |
| [ES-0011](ES-0011-import-surove-radky-a-klic-proti-zdvojeni.md) | Import drží surové řádky a klíč proti zdvojení a soubor ukládá celý, nebo vůbec | Data | 2026-12-09 | Platí |
| [ES-0012](ES-0012-data-patri-uzivateli.md) | Data a nastavení patří uživateli a tržní data jsou společná | Data | 2026-12-21 | Platí |
| [ES-0013](ES-0013-openapi-a-generovany-klient.md) | Smlouvou API je dokument OpenAPI v repozitáři a klienta z něj generuje Orval | API a integrace | 2026-12-07 | Platí |
| [ES-0014](ES-0014-ceny-yahoo-kurzy-cnb.md) | Ceny jsou z Yahoo Finance, kurzy z ČNB a obojí se ukládá v databázi | API a integrace | 2026-12-08 | Platí |
| [ES-0015](ES-0015-penezenka-z-verejnych-adres.md) | Hardwarová peněženka se čte z blockchainu podle veřejných adres | API a integrace | 2026-12-14 | Platí |
| [ES-0016](ES-0016-angular-bez-zon-server-rozhoduje.md) | Rozhoduje server, zaokrouhluje se až při zobrazení a výběr je v adrese | Architektura | 2026-12-07 | Platí |
| [ES-0017](ES-0017-vlastni-komponenty-a-tmavy-vzhled.md) | Aplikace je jen tmavá, s vlastními tokeny, písmy, grafy a kalendářem | Frontend a UI | 2026-12-08 | Platí |
| [ES-0018](ES-0018-desktop-a-mobil-rovnocenne.md) | Desktop a mobil jsou rovnocenné a aplikace je instalovatelná bez offline režimu | Frontend a UI | 2026-12-07 | Platí |
| [ES-0019](ES-0019-soukromy-rezim.md) | Soukromý režim částky rozmaže nebo nahradí ukázkovými | Frontend a UI | 2026-12-15 | Platí |
| [ES-0022](ES-0022-tajemstvi-a-klice-zdroju.md) | Tajemství jsou jen v proměnných prostředí a klíče zdrojů šifrované v databázi | Bezpečnost a přihlášení | 2026-12-15 | Platí |
| [ES-0023](ES-0023-analyzatory-a-format.md) | Backend hlídají analyzátory Meziantou a Roslynator a formát `dotnet format` | Testování a kvalita | 2026-12-07 | Platí |
| [ES-0024](ES-0024-jedna-sada-kontrol.md) | Každá kontrola je skript `dotnet r` a CI volá tytéž skripty | CI, verze a závislosti | 2026-12-07 | Platí |
| [ES-0026](ES-0026-reverzni-proxy.md) | Aplikace běží za reverzní proxy a přeposlaným hlavičkám věří jen z její sítě | Nasazení a provoz | 2026-12-07 | Platí |
| [ES-0027](ES-0027-opentelemetry.md) | Název služby v telemetrii je `evilstock` a instanci nese `host.name` | Telemetrie | 2026-12-07 | Platí |
| [ES-0028](ES-0028-co-se-loguje.md) | Log nese jen identifikátory: žádné částky, čísla účtů, adresy peněženek ani přihlašovací údaje | Telemetrie | 2026-12-15 | Platí |
| [ES-0030](ES-0030-overeni-v-bezici-aplikaci.md) | Agent změnu ověřuje ve spuštěné aplikaci přes skill `run-app` | Práce s AI | 2026-12-07 | Platí |
| [ES-0031](ES-0031-urovne-dokumentace.md) | Dokumentace má úrovně a každá věc stojí na jednom místě | Dokumentace a pravidla repozitáře | 2026-12-07 | Platí |
| [ES-0032](ES-0032-enumerace-je-vzdy-nazev.md) | Klíč zámku v databázi se počítá z názvu hodnoty enumerace | Data | 2026-12-27 | Platí |
| [ES-0033](ES-0033-bezpecnostni-funkce-z-knihoven.md) | Bezpečnostní funkce dávají ASP.NET Core Identity, Microsoft.IdentityModel a .NET | Bezpečnost a přihlášení | 2026-12-26 | Platí |
| [ES-0034](ES-0034-vlastni-prihlaseni-heslem-a-odhlaseni.md) | Přihlášení je vlastní, heslem, a jde ukončit na tomto zařízení i na všech | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [ES-0035](ES-0035-ochrana-v-prohlizeci-a-prisne-hlavicky.md) | API je jen pro vlastní origin, přihlášení je výchozí a hlavičky dává `SecurityHeadersMiddleware` | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [ES-0036](ES-0036-jeden-predkompilovany-image.md) | Image staví `Dockerfile` ve třech fázích, s ReadyToRun a vypnutým `TieredPGO` | Nasazení a provoz | 2026-12-26 | Platí |
| [ES-0037](ES-0037-bez-exportu-dat.md) | Aplikace záměrně nenabízí export dat uživatele | Data | 2026-12-28 | Platí |
| [ES-0038](ES-0038-kurz-roku-se-pamatuje.md) | Druh kurzu se pamatuje po letech a rok přidělení určuje nabývací cenu akcií | Data | 2027-01-02 | Platí |
| [ES-0039](ES-0039-fuze-a-spin-off-zapisuje-uzivatel.md) | Fúzi a spin-off zapisuje uživatel a cena i den nabytí přecházejí na nový titul | Data | 2027-01-02 | Platí |

### Zrušená a nahrazená

| ADR | Rozhodnutí | Oblast | Datum | Stav |
| --- | --- | --- | --- | --- |
| [ES-0020](superseded/ES-0020-vlastni-prihlaseni-heslem.md) | Přihlášení je vlastní, heslem, s tokeny v cookies nedostupných skriptu | Bezpečnost a přihlášení | 2026-12-08 | Nahrazeno ES-0034 |
| [ES-0021](superseded/ES-0021-ochrana-v-prohlizeci.md) | API je jen pro vlastní origin, přihlášení je výchozí a hlavičky dává jedno místo | Bezpečnost a přihlášení | 2026-12-07 | Nahrazeno ES-0035 |
| [ES-0025](superseded/ES-0025-jeden-image.md) | Aplikace se vydává jako jeden image s průběžným a vydaným tagem | Nasazení a provoz | 2026-12-07 | Nahrazeno ES-0036 |
| [ES-0029](superseded/ES-0029-instrukce-pro-ai.md) | Instrukce pro AI jsou krátká pravidla po oblastech se stropem délky | Práce s AI | 2026-12-07 | Nahrazeno SHR-0019 |
