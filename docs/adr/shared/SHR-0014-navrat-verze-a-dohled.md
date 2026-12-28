# SHR-0014: Návrat ke starší verzi po migraci ani dohled se předem neřeší

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Aplikace se serverem migruje databázi při startu. Návrat ke starší verzi po migraci zaručený není.
Na výpadek ani na chybu v logu nic neupozorní.

## Rozhodnutí

- Návrat ke starší verzi po migraci se řeší, až když nastane.
- Migrace jdou jen vpřed a nemusí být slučitelné s předchozí verzí aplikace.
- Dostupnost, chyby v logu ani zálohy nikdo nehlídá a upozornění nechodí. Aplikace s přihlášením
  jiným uživatelům neslouží.

## Zvažované alternativy

- Mazat sloupce a tabulky až ve vydání po tom, které je přestalo používat: pro dnešní provoz zbytečně
  složité.
- Hlídání dostupnosti mimo NAS a upozornění ze Seq: zatím není potřeba.

## Důsledky

- Chybné vydání s migrací může vyžadovat opravu novou verzí, nebo obnovu ze zálohy.
- O výpadku se vlastník dozví, až když aplikaci použije.

## Zdroje

- [SHR-0009](SHR-0009-produkce-a-staging.md)
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
