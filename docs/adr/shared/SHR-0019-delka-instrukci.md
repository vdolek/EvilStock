# SHR-0019: Délku instrukcí hlídá volný limit na soubor a otázka při review

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Limity zavedl vlastník v době, kdy AI do instrukcí stále něco přidávala. Dnes je AI mění jen na jeho
žádost ([SHR-0005](SHR-0005-instrukce-pro-ai.md)). Celkový limit byl vyčerpaný a každé delší společné
pravidlo shodilo CI.

## Rozhodnutí

- Soubor instrukcí má nejvýš 200 řádků. Celkový limit není.
- Limit je všude stejný, je v `.claude/instruction-limits.json` a hlídá ho CI.
- Review změněné instrukce odpoví i na to, jestli je potřeba.

## Zvažované alternativy

- 80 řádků na soubor a celkový limit podle aplikace: platilo dřív. Schválená pravidla se kvůli němu
  krátila a limit se zvedal o jednotlivé řádky.
- Žádný limit: nezachytil by soubor, který se omylem rozroste.

## Důsledky

- Příliš dlouhá instrukce shodí CI.
- Celkovou délku instrukcí hlídá jen review a vlastník.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
