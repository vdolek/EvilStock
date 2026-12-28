# ES-0032: Klíč zámku v databázi se počítá z názvu hodnoty enumerace

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Data
- **Důvod:** odvozený

## Kontext

S enumerací se pracuje jako s textem ([SHR-0020](shared/SHR-0020-enumerace-je-text.md)). Čísla v
deklaracích zrušil pull request [#173](https://github.com/vdolek/EvilStock/pull/173).

## Rozhodnutí

- Klíč zámku v databázi ([ES-0008](ES-0008-prace-na-pozadi-se-zamkem-v-databazi.md)) se počítá
  z názvu hodnoty.
- Enumerace uvnitř `jsonb` je text s názvem.
- RCS1161 je vypnuté ([SHR-0020](shared/SHR-0020-enumerace-je-text.md)).

## Zvažované alternativy

- Čísla v databázi: dřívější stav do #173 ([ES-0010](ES-0010-konvence-schematu.md)).
- Textový sloupec místo nativního typu: platí nativní typ; nepřijme jinou hodnotu než z enumerace.
  Odvozeno.

## Důsledky

- Surové záznamy splitů z Trading 212 stažené dřív nesou druh transakce jako číslo. Aplikace ho
  z nich nečte.

## Zdroje

- [PostgresDistributedLock.cs](../../src/Business/EvilStock.Business/Lock/PostgresDistributedLock.cs),
  [EnumColumnTests.cs](../../src/Tests/EvilStock.Tests/Data/EnumColumnTests.cs)
- PR [#173](https://github.com/vdolek/EvilStock/pull/173)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
