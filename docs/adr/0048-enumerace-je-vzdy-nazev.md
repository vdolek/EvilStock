# ADR-0048: Enumerace se ukládá a posílá jako název, nikdy jako číslo

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Data
- **Důvod:** odvozený

## Kontext

Hodnota enumerace v C# má název a číslo podle pořadí deklarace. Čísla v deklaracích zrušil pull
request [#173](https://github.com/vdolek/EvilStock/pull/173), takže přidání nebo přesun hodnoty
uprostřed enumerace čísla posune.

## Rozhodnutí

- V databázi je enumerace nativní typ PostgreSQL s názvy hodnot
  ([ADR-0011](0011-konvence-schematu.md)). Enumerace uvnitř `jsonb` je text s názvem.
- V API je enumerace text s názvem: v těle, v cestě i v parametrech dotazu.
  Čte ji standardní cesta frameworku: `JsonStringEnumConverter` v těle, výchozí vazba v cestě
  a dotazu. Číslo v těle a neznámá hodnota jsou chybný požadavek.
- Kód se o číslo enumerace neopírá: neindexuje jím a neodvozuje z něj klíč. Klíč zámku v databázi
  ([ADR-0009](0009-prace-na-pozadi-se-zamkem-v-databazi.md)) se počítá z názvu.
- Pořadí deklarace smí určit jen pořadí, ve kterém se hodnoty řadí a vypisují.
- RCS1161, které chce v deklaraci čísla, je vypnuté ([ADR-0025](0025-analyzatory-a-format.md)).

## Zvažované alternativy

- Čísla v databázi: dřívější stav do #173 ([ADR-0011](0011-konvence-schematu.md)).
- Textový sloupec místo nativního typu: platí nativní typ; nepřijme jinou hodnotu než z enumerace.
  Odvozeno.
- Vlastní převodník a vazba, které berou jen přesný název jedné hodnoty: vlastník je odmítl, na
  běžnou věc stačí framework.

## Důsledky

- Odvozeno: přesun hodnoty v enumeraci nezmění význam uložených dat, požadavků ani zámků.
- API přijme název i s jinou velikostí písmen a názvy oddělené čárkou, které se spojí v jinou
  hodnotu. V cestě a dotazu přijme i číslo existující hodnoty. Aplikace posílá přesné názvy.
- Přejmenování hodnoty je změna uložených dat a smlouvy API.
- Surové záznamy splitů z Trading 212 stažené dřív nesou druh transakce jako číslo. Aplikace ho
  z nich nečte.

## Zdroje

- [Bootstrap.cs](../../src/Api/EvilStock.Api/Bootstrap.cs),
  [PostgresDistributedLock.cs](../../src/Business/EvilStock.Business/Lock/PostgresDistributedLock.cs),
  [EnumColumnTests.cs](../../src/Tests/EvilStock.Tests/Data/EnumColumnTests.cs)
- PR [#173](https://github.com/vdolek/EvilStock/pull/173)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
