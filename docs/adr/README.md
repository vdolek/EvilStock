# ADR — záznamy rozhodnutí

ADR (architecture decision record) zapisuje jedno významné rozhodnutí o EvilStock: co platí,
proč a z čeho se vybíralo. [SDD](../sdd/README.md) říká, co aplikace dělá a jak se oblast
chová; ADR na ně odkazuje a jejich text neopakuje.

## Konvence

- Česky, styl podle `.claude/rules/writing.md`.
- Struktura podle [0000-sablona.md](0000-sablona.md).
- Soubory `NNNN-<slug>.md`, slug bez diakritiky. Číslo se nemění a znovu nepoužívá.
- Významné je rozhodnutí, které určuje tvar aplikace nebo způsob práce a jehož změna by se
  dotkla víc míst než jednoho souboru: technologie, hranice vrstev, model dat, smlouva API,
  bezpečnost, nasazení, postup práce a pravidla repozitáře. Chování jedné obrazovky patří SDD.
- Nové nebo změněné významné rozhodnutí přináší ADR ve stejném pull requestu (`CLAUDE.md`).
- Rozhodnutí, které jiné nahradí, dostane stav `Nahrazeno ADR-NNNN` a jinak se nemění; nové
  ADR ho uvádí v sekci Zvažované alternativy. Upřesnění platného rozhodnutí se zapisuje do jeho
  ADR.
- **Datum rozhodnutí** je den, kdy rozhodnutí vstoupilo do `master`; u rozhodnutí o více
  krocích den prvního.
- **Důvod** říká, odkud zdůvodnění je:
  - `doložený` — stojí v repozitáři nebo v popisu pull requestu;
  - `potvrzený vlastníkem` — rozhodl nebo potvrdil vlastník a repozitář důvod nenese;
  - `odvozený` — není zapsaný nikde; ADR ho odvozuje a označuje slovem „Odvozeno“.
- Zdroje jsou soubory repozitáře a pull requesty; vnější odkaz jen na veřejnou dokumentaci,
  o kterou se rozhodnutí opírá. Příklady jsou smyšlené.

## Oblasti

Produkt a rozsah · Architektura · Data · API a integrace · Frontend a UI · Bezpečnost
a přihlášení · Testování a kvalita · CI, verze a závislosti · Nasazení a provoz · Telemetrie ·
Práce s AI · Dokumentace a pravidla repozitáře

## Rejstřík

| ADR | Rozhodnutí | Oblast | Datum |
| --- | --- | --- | --- |
| [0001](0001-zaznam-rozhodnuti.md) | Významná rozhodnutí se zapisují jako ADR | Dokumentace a pravidla repozitáře | 2026-12-26 |
| [0002](0002-osobni-evidence-investic.md) | EvilStock je osobní evidence investic bez registrace a správy uživatelů | Produkt a rozsah | 2026-12-08 |
| [0003](0003-koruny-dny-a-vazene-vynosy.md) | Celek se vede v korunách po dnech a výnos se měří dvěma váženými výnosy | Produkt a rozsah | 2026-12-08 |
| [0004](0004-zdroje-dat-bez-napodobeni-prihlaseni.md) | Data přicházejí stažením, exportem nebo ručním zápisem, nikdy napodobením přihlášení | Produkt a rozsah | 2026-12-08 |
| [0005](0005-dane-jako-podklad.md) | Daně jsou podklad k přiznání s párováním FIFO po účtech | Produkt a rozsah | 2026-12-18 |
| [0006](0006-jeden-proces-a-jeden-origin.md) | Jeden proces slouží API i frontend ze stejného originu | Architektura | 2026-12-07 |
| [0007](0007-vrstvy-a-kontraktni-dto.md) | Vrstvy mají jeden směr závislostí a kontraktní DTO bez mapovací vrstvy | Architektura | 2026-12-07 |
| [0008](0008-stav-jen-v-postgresql.md) | Stav drží jen PostgreSQL a aplikace běží v libovolném počtu instancí | Architektura | 2026-12-07 |
| [0009](0009-prace-na-pozadi-se-zamkem-v-databazi.md) | Práce na pozadí běží ve vlastní službě v procesu se zámkem v databázi | Architektura | 2026-12-09 |
| [0010](0010-stav-se-pocita-pri-dotazu.md) | Ukládají se jen transakce a ceny a stav se počítá při dotazu | Data | 2026-12-08 |
| [0011](0011-konvence-schematu.md) | Schéma drží jednotné konvence a výčty jsou nativní typy PostgreSQL | Data | 2026-12-07 |
| [0012](0012-import-surove-radky-a-klic-proti-zdvojeni.md) | Import drží surové řádky a klíč proti zdvojení a soubor ukládá celý, nebo vůbec | Data | 2026-12-09 |
| [0013](0013-data-patri-uzivateli.md) | Data a nastavení patří uživateli a tržní data jsou společná | Data | 2026-12-21 |
| [0014](0014-openapi-a-generovany-klient.md) | Smlouvou API je dokument OpenAPI v repozitáři a frontend volá jen generovaného klienta | API a integrace | 2026-12-07 |
| [0015](0015-ceny-yahoo-kurzy-cnb.md) | Ceny jsou z Yahoo Finance, kurzy z ČNB a obojí se ukládá v databázi | API a integrace | 2026-12-08 |
| [0016](0016-penezenka-z-verejnych-adres.md) | Hardwarová peněženka se čte z blockchainu podle veřejných adres | API a integrace | 2026-12-14 |
| [0017](0017-angular-bez-zon-server-rozhoduje.md) | Frontend je Angular bez zón se signály a rozhoduje server | Frontend a UI | 2026-12-07 |
| [0018](0018-vlastni-komponenty-a-tmavy-vzhled.md) | Vzhled stojí na vlastních komponentách nad tokeny a je jen tmavý | Frontend a UI | 2026-12-08 |
| [0019](0019-desktop-a-mobil-rovnocenne.md) | Desktop a mobil jsou rovnocenné a aplikace je instalovatelná bez offline režimu | Frontend a UI | 2026-12-07 |
| [0020](0020-soukromy-rezim.md) | Soukromý režim částky rozmaže nebo nahradí ukázkovými | Frontend a UI | 2026-12-15 |
| [0021](0021-vlastni-prihlaseni-heslem.md) | Přihlášení je vlastní, heslem, s tokeny v cookies nedostupných skriptu | Bezpečnost a přihlášení | 2026-12-08 |
| [0022](0022-ochrana-v-prohlizeci.md) | API je jen pro vlastní origin, přihlášení je výchozí a hlavičky dává jedno místo | Bezpečnost a přihlášení | 2026-12-07 |
| [0023](0023-tajemstvi-a-klice-zdroju.md) | Tajemství jsou jen v proměnných prostředí a klíče zdrojů šifrované v databázi | Bezpečnost a přihlášení | 2026-12-15 |
| [0024](0024-co-se-testuje.md) | Testy hlídají pravidla a logiku, databázové běží na skutečném PostgreSQL | Testování a kvalita | 2026-12-07 |
| [0025](0025-analyzatory-a-format.md) | Styl a kvalitu kódu drží analyzátory, lint a formátovač a nález se nepotlačuje | Testování a kvalita | 2026-12-07 |
| [0026](0026-jedna-sada-kontrol.md) | Jedna sada kontrol běží místně i v CI a image vzniká jen z commitu, který prošel | CI, verze a závislosti | 2026-12-07 |
| [0027](0027-pripnute-verze-a-dependabot.md) | Verze nástrojů a závislostí jsou připnuté a aktualizuje je Dependabot | CI, verze a závislosti | 2026-12-07 |
| [0028](0028-verze-aplikace.md) | Verzi určuje tag release a aplikace ji ukazuje komukoli | CI, verze a závislosti | 2026-12-25 |
| [0029](0029-jeden-image.md) | Aplikace se vydává jako jeden kontejnerový image s průběžnou a vydanou značkou | Nasazení a provoz | 2026-12-07 |
| [0030](0030-reverzni-proxy.md) | Aplikace běží za reverzní proxy a přeposlaným hlavičkám věří jen z její sítě | Nasazení a provoz | 2026-12-07 |
| [0031](0031-automaticke-nasazeni.md) | Publikovaný image se nasazuje sám, průběžný do Stagingu a release do Production | Nasazení a provoz | 2026-12-22 |
| [0032](0032-opentelemetry.md) | Logy a trasy jdou přes OpenTelemetry a jejich export zapíná proměnná prostředí | Telemetrie | 2026-12-07 |
| [0033](0033-co-se-loguje.md) | Loguje se jeden záznam na požadavek API a výsledky, nikdy obsah | Telemetrie | 2026-12-15 |
| [0034](0034-instrukce-pro-ai.md) | Instrukce pro AI jsou krátká pravidla po oblastech se stropem délky | Práce s AI | 2026-12-07 |
| [0035](0035-instrukce-drzi-vlastnik.md) | Instrukce mění jen vlastník a nejasnost je otázka na něj | Práce s AI | 2026-12-07 |
| [0036](0036-vetev-pull-request-a-review.md) | Každá změna jde pull requestem, který projde code review, a slučuje jen vlastník | Práce s AI | 2026-12-07 |
| [0037](0037-overeni-v-bezici-aplikaci.md) | Agent změnu ověřuje ve spuštěné aplikaci a změněná obrazovka nese snímky | Práce s AI | 2026-12-07 |
| [0038](0038-urovne-dokumentace.md) | Dokumentace má úrovně a každá věc stojí na jednom místě | Dokumentace a pravidla repozitáře | 2026-12-07 |
| [0039](0039-jazyk-a-styl-textu.md) | Kód a commity jsou anglicky, dokumentace česky, GitHub dvojjazyčně a text je co nejkratší | Dokumentace a pravidla repozitáře | 2026-12-07 |
| [0040](0040-verejny-repozitar.md) | Repozitář je veřejný, kód proprietární a skutečná data do něj nepatří | Dokumentace a pravidla repozitáře | 2026-12-09 |
| [0041](0041-plan-navrh-a-rada-pull-requestu.md) | Větší změna má předem schválený plán a návrh a jde řadou navazujících pull requestů | Práce s AI | 2026-12-26 |
| [0042](0042-stitky-stavu-pull-requestu.md) | Stav pull requestu agenta nese jeden štítek a udržuje ho workflow | Práce s AI | 2026-12-26 |
