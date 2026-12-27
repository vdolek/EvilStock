# ADR-0048: Výčet se ukládá a posílá jako název, nikdy jako číslo

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Data
- **Důvod:** odvozený

## Kontext

Hodnota výčtu v C# má název a číslo podle pořadí deklarace. Čísla v deklaracích zrušil pull
request [#173](https://github.com/vdolek/EvilStock/pull/173), takže přidání nebo přesun hodnoty
uprostřed výčtu čísla posune.

## Rozhodnutí

- V databázi je výčet nativní typ PostgreSQL s názvy hodnot
  ([ADR-0011](0011-konvence-schematu.md)). Výčet uvnitř `jsonb` je text s názvem.
- V API je výčet text s názvem: v těle, v cestě i v parametrech dotazu. Přijímá
  se jen přesný název jedné hodnoty; číslo i seznam názvů s čárkou je chybný požadavek.
- Kód se o číslo výčtu neopírá: neindexuje jím a neodvozuje z něj klíč. Klíč zámku v databázi
  ([ADR-0009](0009-prace-na-pozadi-se-zamkem-v-databazi.md)) se počítá z názvu.
- Pořadí deklarace smí určit jen pořadí, ve kterém se hodnoty řadí a vypisují.
- RCS1161, které chce v deklaraci čísla, je vypnuté ([ADR-0025](0025-analyzatory-a-format.md)).

## Zvažované alternativy

- Čísla v databázi: dřívější stav do #173 ([ADR-0011](0011-konvence-schematu.md)).
- Textový sloupec místo nativního typu: platí nativní typ; nepřijme jinou hodnotu než z výčtu.
  Odvozeno.
- Přijímat v API i čísla a názvy oddělené čárkou, jak to dělá výchozí nastavení ASP.NET Core:
  platí jen názvy, které uvádí dokument OpenAPI. Názvy s čárkou by se spojily přes svá čísla
  v jinou hodnotu. Odvozeno.

## Důsledky

- Odvozeno: přesun hodnoty ve výčtu nezmění význam uložených dat, požadavků ani zámků.
- Přejmenování hodnoty je změna uložených dat a smlouvy API.
- Surové záznamy splitů z Trading 212 stažené dřív nesou druh transakce jako číslo. Aplikace ho
  z nich nečte.

## Zdroje

- [Bootstrap.cs](../../src/Api/EvilStock.Api/Bootstrap.cs),
  [EnumNameBinder.cs](../../src/Api/EvilStock.Api/EnumNameBinder.cs),
  [EnumNameConverter.cs](../../src/Api/EvilStock.Api/EnumNameConverter.cs),
  [PostgresDistributedLock.cs](../../src/Business/EvilStock.Business/Lock/PostgresDistributedLock.cs),
  [EnumColumnTests.cs](../../src/Tests/EvilStock.Tests/Data/EnumColumnTests.cs)
- PR [#173](https://github.com/vdolek/EvilStock/pull/173)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
