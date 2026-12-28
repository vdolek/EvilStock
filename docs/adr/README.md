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
| [0001](0001-zaznam-rozhodnuti.md) | Významná rozhodnutí se zapisují jako ADR | Dokumentace a pravidla repozitáře | 2026-12-26 | Platí |
| [0002](0002-osobni-evidence-investic.md) | EvilStock je osobní evidence investic bez registrace a správy uživatelů | Produkt a rozsah | 2026-12-08 | Platí |
| [0003](0003-koruny-dny-a-vazene-vynosy.md) | Celek se vede v korunách po dnech a výnos se měří dvěma váženými výnosy | Produkt a rozsah | 2026-12-08 | Platí |
| [0004](0004-zdroje-dat-bez-napodobeni-prihlaseni.md) | Data přicházejí stažením, exportem nebo ručním zápisem, nikdy napodobením přihlášení | API a integrace | 2026-12-08 | Platí |
| [0005](0005-dane-jako-podklad.md) | Daně jsou podklad k přiznání s párováním FIFO po účtech | Produkt a rozsah | 2026-12-18 | Platí |
| [0006](0006-jeden-proces-a-jeden-origin.md) | Jeden proces slouží API i frontend ze stejného originu | Architektura | 2026-12-07 | Platí |
| [0007](0007-vrstvy-a-kontraktni-dto.md) | Vrstvy mají jeden směr závislostí a kontraktní DTO bez mapovací vrstvy | Architektura | 2026-12-07 | Platí |
| [0008](0008-stav-jen-v-postgresql.md) | Stav drží jen PostgreSQL a aplikace běží v libovolném počtu instancí | Architektura | 2026-12-07 | Platí |
| [0009](0009-prace-na-pozadi-se-zamkem-v-databazi.md) | Práce na pozadí běží ve vlastní službě v procesu se zámkem v databázi | Architektura | 2026-12-09 | Platí |
| [0010](0010-stav-se-pocita-pri-dotazu.md) | Ukládají se jen transakce a ceny a stav se počítá při dotazu | Data | 2026-12-08 | Platí |
| [0011](0011-konvence-schematu.md) | Schéma drží jednotné konvence a enumerace jsou nativní typy PostgreSQL | Data | 2026-12-07 | Platí |
| [0012](0012-import-surove-radky-a-klic-proti-zdvojeni.md) | Import drží surové řádky a klíč proti zdvojení a soubor ukládá celý, nebo vůbec | Data | 2026-12-09 | Platí |
| [0013](0013-data-patri-uzivateli.md) | Data a nastavení patří uživateli a tržní data jsou společná | Data | 2026-12-21 | Platí |
| [0014](0014-openapi-a-generovany-klient.md) | Smlouvou API je dokument OpenAPI v repozitáři a frontend volá jen generovaného klienta | API a integrace | 2026-12-07 | Platí |
| [0015](0015-ceny-yahoo-kurzy-cnb.md) | Ceny jsou z Yahoo Finance, kurzy z ČNB a obojí se ukládá v databázi | API a integrace | 2026-12-08 | Platí |
| [0016](0016-penezenka-z-verejnych-adres.md) | Hardwarová peněženka se čte z blockchainu podle veřejných adres | API a integrace | 2026-12-14 | Platí |
| [0017](0017-angular-bez-zon-server-rozhoduje.md) | Frontend je Angular bez zón se signály a rozhoduje server | Architektura | 2026-12-07 | Platí |
| [0018](0018-vlastni-komponenty-a-tmavy-vzhled.md) | Vzhled stojí na vlastních komponentách nad tokeny a je jen tmavý | Frontend a UI | 2026-12-08 | Platí |
| [0019](0019-desktop-a-mobil-rovnocenne.md) | Desktop a mobil jsou rovnocenné a aplikace je instalovatelná bez offline režimu | Frontend a UI | 2026-12-07 | Platí |
| [0020](0020-soukromy-rezim.md) | Soukromý režim částky rozmaže nebo nahradí ukázkovými | Frontend a UI | 2026-12-15 | Platí |
| [0021](0021-vlastni-prihlaseni-heslem.md) | Přihlášení je vlastní, heslem, s tokeny v cookies nedostupných skriptu | Bezpečnost a přihlášení | 2026-12-08 | Nahrazeno ADR-0051 |
| [0022](0022-ochrana-v-prohlizeci.md) | API je jen pro vlastní origin, přihlášení je výchozí a hlavičky dává jedno místo | Bezpečnost a přihlášení | 2026-12-07 | Nahrazeno ADR-0052 |
| [0023](0023-tajemstvi-a-klice-zdroju.md) | Tajemství jsou jen v proměnných prostředí a klíče zdrojů šifrované v databázi | Bezpečnost a přihlášení | 2026-12-15 | Platí |
| [0024](0024-co-se-testuje.md) | Testy hlídají pravidla a logiku, databázové běží na skutečném PostgreSQL | Testování a kvalita | 2026-12-07 | Platí |
| [0025](0025-analyzatory-a-format.md) | Styl a kvalitu kódu drží analyzátory, lint a formátovač a nález se nepotlačuje | Testování a kvalita | 2026-12-07 | Platí |
| [0026](0026-jedna-sada-kontrol.md) | Jedna sada kontrol běží lokálně i v CI a image vzniká jen z commitu, který prošel | CI, verze a závislosti | 2026-12-07 | Platí |
| [0027](0027-pripnute-verze-a-dependabot.md) | Verze nástrojů a závislostí jsou připnuté a aktualizuje je Dependabot | CI, verze a závislosti | 2026-12-07 | Platí |
| [0028](0028-verze-aplikace.md) | Verzi určuje tag release a aplikace ji ukazuje komukoli | CI, verze a závislosti | 2026-12-25 | Platí |
| [0029](0029-jeden-image.md) | Aplikace se vydává jako jeden image s průběžným a vydaným tagem | Nasazení a provoz | 2026-12-07 | Nahrazeno ADR-0053 |
| [0030](0030-reverzni-proxy.md) | Aplikace běží za reverzní proxy a přeposlaným hlavičkám věří jen z její sítě | Nasazení a provoz | 2026-12-07 | Platí |
| [0031](0031-automaticke-nasazeni.md) | Publikovaný image se nasazuje sám, průběžný do Stagingu a release do Production | Nasazení a provoz | 2026-12-22 | Platí |
| [0032](0032-opentelemetry.md) | Logy a trasy jdou přes OpenTelemetry a jejich export zapíná proměnná prostředí | Telemetrie | 2026-12-07 | Platí |
| [0033](0033-co-se-loguje.md) | Loguje se jeden záznam na požadavek API a výsledky, nikdy obsah | Telemetrie | 2026-12-15 | Platí |
| [0034](0034-instrukce-pro-ai.md) | Instrukce pro AI jsou krátká pravidla po oblastech se stropem délky | Práce s AI | 2026-12-07 | Nahrazeno ADR-0054 |
| [0035](0035-instrukce-drzi-vlastnik.md) | Instrukce mění jen vlastník a nejasnost je otázka na něj | Práce s AI | 2026-12-07 | Platí |
| [0036](0036-vetev-pull-request-a-review.md) | Každá změna jde pull requestem, který projde code review, a slučuje jen vlastník | Práce s AI | 2026-12-07 | Platí |
| [0037](0037-overeni-v-bezici-aplikaci.md) | Agent změnu ověřuje ve spuštěné aplikaci a změněná obrazovka nese snímky | Práce s AI | 2026-12-07 | Platí |
| [0038](0038-urovne-dokumentace.md) | Dokumentace má úrovně a každá věc stojí na jednom místě | Dokumentace a pravidla repozitáře | 2026-12-07 | Platí |
| [0039](0039-jazyk-a-styl-textu.md) | Kód a commity jsou anglicky, dokumentace česky, GitHub dvojjazyčně a text je co nejkratší | Dokumentace a pravidla repozitáře | 2026-12-07 | Platí |
| [0040](0040-verejny-repozitar.md) | Repozitář je veřejný, kód proprietární a skutečná data do něj nepatří | Dokumentace a pravidla repozitáře | 2026-12-09 | Platí |
| [0041](0041-plan-navrh-a-rada-pull-requestu.md) | Větší změna má předem schválený plán a návrh a jde řadou navazujících pull requestů | Práce s AI | 2026-12-26 | Platí |
| [0042](0042-stitky-stavu-pull-requestu.md) | Stav pull requestu agenta nese jeden štítek a udržuje ho workflow | Práce s AI | 2026-12-26 | Platí |
| [0043](0043-opravy-v-puvodnich-commitech.md) | Opravy z review patří do původních commitů a větve nad nimi se přeskládají | Práce s AI | 2026-12-26 | Platí |
| [0044](0044-github-hlida-zranitelnosti-a-tajemstvi.md) | Zranitelnosti a uniklá tajemství hlídá GitHub | Bezpečnost a přihlášení | 2026-12-26 | Platí |
| [0045](0045-vymena-klicu-a-tokenu.md) | Klíče a tokeny se mění jen při podezření na únik nebo při vypršení | Bezpečnost a přihlášení | 2026-12-26 | Platí |
| [0046](0046-podporovane-prohlizece.md) | Podporují se poslední verze Chrome, Edge a Safari a přístupnost se neřeší | Frontend a UI | 2026-12-26 | Platí |
| [0047](0047-bez-dohledu-a-navratu-verze.md) | Dohled, upozornění ani návrat ke starší verzi po migraci se zatím neřeší | Nasazení a provoz | 2026-12-26 | Platí |
| [0048](0048-enumerace-je-vzdy-nazev.md) | Enumerace se ukládá a posílá jako název, nikdy jako číslo | Data | 2026-12-27 | Platí |
| [0049](0049-bezpecnostni-funkce-z-knihoven.md) | Bezpečnostní funkce jsou jen z oficiálních knihoven | Bezpečnost a přihlášení | 2026-12-26 | Platí |
| [0050](0050-prohlizec-pro-ai.md) | AI zkouší v prohlížeči přes rozšíření Claude in Chrome | Práce s AI | 2026-12-28 | Platí |
| [0051](0051-vlastni-prihlaseni-heslem-a-odhlaseni.md) | Přihlášení je vlastní, heslem, a jde ukončit na tomto zařízení i na všech | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0052](0052-ochrana-v-prohlizeci-a-prisne-hlavicky.md) | API je jen pro vlastní origin a hlavičky dává jedno místo, co nejpřísnější | Bezpečnost a přihlášení | 2026-12-27 | Platí |
| [0053](0053-jeden-predkompilovany-image.md) | Aplikace se vydává jako jeden předkompilovaný image s průběžným a vydanými tagy | Nasazení a provoz | 2026-12-26 | Platí |
| [0054](0054-delka-instrukci.md) | Instrukce pro AI jsou krátká pravidla po oblastech s limitem jen na soubor | Práce s AI | 2026-12-27 | Platí |
| [0055](0055-nejmensi-opravneni-workflow.md) | Workflow běží s nejmenšími oprávněními | CI, verze a závislosti | 2026-12-07 | Platí |
| [0056](0056-pomocna-funkce-s-jednim-volanim.md) | Pomocná funkce smí mít jedno místo volání, když pojmenuje krok nebo výsledek | Testování a kvalita | 2026-12-09 | Platí |
| [0057](0057-komprese-odpovedi-api.md) | Odpovědi API se komprimují; odpověď s tajemstvím ne | Bezpečnost a přihlášení | 2026-12-21 | Platí |
| [0058](0058-bez-exportu-dat.md) | Aplikace záměrně nenabízí export dat uživatele | Data | 2026-12-28 | Platí |
| [0059](0059-presne-verze-balicku.md) | Balíčky npm mají přesné verze | CI, verze a závislosti | 2026-12-28 | Platí |
| [0060](0060-zakaz-vyhledavacu.md) | Aplikace zakazuje indexování všem vyhledávačům | Bezpečnost a přihlášení | 2026-12-28 | Platí |
| [0061](0061-snimky-pred-a-po.md) | Popis pull requestu končí tabulkou snímků před změnou a po ní | Práce s AI | 2026-12-28 | Platí |
| [0062](0062-okno-pro-necekane-chyby.md) | Nečekaná chyba otevře okno s popisem a podrobnostmi ke zkopírování | Frontend a UI | 2026-12-28 | Platí |
| [0063](0063-token-nasazeni-v-prostredi.md) | Token nasazení je secret prostředí `docker-home`, které smí použít jen větev `master` | Bezpečnost a přihlášení | 2026-12-28 | Platí |
| [0064](0064-pripnute-zakladni-image.md) | Základní image jsou připnuté na tag a digest; obojí posouvá Dependabot | CI, verze a závislosti | 2026-12-28 | Platí |
