# ES-0016: Rozhoduje server, zaokrouhluje se až při zobrazení a výběr je v adrese

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

Frontend v Angularu ([SHR-0031](shared/SHR-0031-frontend-v-angularu.md)) podává týž proces jako API
([ES-0005](ES-0005-jeden-proces-a-jeden-origin.md)). Výpočty stavu, výnosů a daní potřebují
přesná čísla a jedno místo pravdy ([ES-0009](ES-0009-stav-se-pocita-pri-dotazu.md)).

## Rozhodnutí

- Frontend renderuje a sbírá vstup; rozhoduje server. Co server spočítá, frontend nepřepočítává.
- Čísla zaokrouhluje jen frontend, při zobrazení; API vrací přesné hodnoty.
- Výběr a období stránky jsou v adrese, takže je přežije obnovení i sdílení odkazu.

Pravidla nese [app.md](../../.claude/rules/app.md) a
[SDD-001](../sdd/sdd-001-architektura.md), Vrstvy; zaokrouhlení a adresu
[SDD-007](../sdd/sdd-007-prehled-a-import.md).

## Zvažované alternativy

- Pamatovat výběr v zařízení nebo nikde (SDD-007, Rozhodnutí): platí adresa; odkaz jde
  zkopírovat.

## Důsledky

- Dvě zobrazení téhož čísla se neliší, protože ho počítá jen server.

## Zdroje

- [.claude/rules/app.md](../../.claude/rules/app.md),
  [SDD-001](../sdd/sdd-001-architektura.md), [SDD-007](../sdd/sdd-007-prehled-a-import.md)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#96](https://github.com/vdolek/EvilStock/pull/96),
  [#158](https://github.com/vdolek/EvilStock/pull/158),
  [#185](https://github.com/vdolek/EvilStock/pull/185)
