# ES-0007: Stav drží jen PostgreSQL a aplikace běží v libovolném počtu instancí

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

Zadání při založení: jeden image, databáze mimo něj a možnost běžet ve více instancích za jednou
proxy.

## Rozhodnutí

- Server mimo PostgreSQL nedrží nic, co by musel sdílet s jinou instancí. Úložiště souborů,
  fronta ani sdílená mezipaměť nejsou.
- Databáze do image nepatří; connection string míří na existující PostgreSQL 18 nebo novější.
- Každá instance při startu aplikuje chybějící migrace pod zámkem databáze; instance startující
  současně na sebe počkají. `/health/live` odpovídá až po migracích.

Podrobnosti nese [SDD-001](../sdd/sdd-001-architektura.md), Více instancí, a
[deploy/README.md](../../deploy/README.md), Více instancí.

## Zvažované alternativy

- Migrace jako samostatný krok nasazení: zůstává jako volba. Migraci při startu jde vypnout
  a aplikovat idempotentní SQL skript, který CI publikuje jako artefakt.
- Jiná alternativa zapsaná není.

## Důsledky

- Instance jde přidat nebo nahradit bez přenosu stavu.
- Nahraný soubor se zpracuje v požadavku a jeho řádky jdou do databáze
  ([ES-0011](ES-0011-import-surove-radky-a-klic-proti-zdvojeni.md)).
- Omezení počtu pokusů o přihlášení na adresu počítá každá instance zvlášť; zámek e-mailu sdílí
  databáze.
- Všechny instance nesou stejný klíč pro podpis tokenů a stejný šifrovací klíč klíčů zdrojů.
- Migrace při startu mění schéma dřív, než doběhnou instance starší verze. Migrace je proto
  slučitelná s předchozí verzí ([ES-0038](ES-0038-migrace-slucitelna-s-predchozi-verzi.md)).

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [deploy/README.md](../../deploy/README.md)
- [src/EvilStock.Host/Program.cs](../../src/EvilStock.Host/Program.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
