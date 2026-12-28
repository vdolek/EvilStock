# ADR-0056: Pomocná funkce smí mít jedno místo volání, když pojmenuje krok nebo výsledek

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-09
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód psaný AI se plnil vrstvami navíc; zákaz funkce pro jediné místo volání ale nutil skládat
kroky do dlouhých metod.

## Rozhodnutí

- Funkce nebo typ smí sloužit jednomu volajícímu, když pojmenuje krok nebo výsledek.
- Obal, který jen předává dál, se nepíše.

Pravidlo nese [code.md](../../.claude/rules/code.md).

## Zvažované alternativy

- Žádný typ, metoda ani funkce pro jediné místo volání: platilo do 2026-12-09.

## Důsledky

- O tom, jestli jméno stojí za samostatnou funkci, rozhoduje autor a review.

## Zdroje

- [.claude/rules/code.md](../../.claude/rules/code.md)
- PR [#18](https://github.com/vdolek/EvilStock/pull/18)
