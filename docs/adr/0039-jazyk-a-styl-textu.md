# ADR-0039: Repozitář je anglicky, produkt a jeho návrh česky a text je co nejkratší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace je česká: rozhraní, daně i zdroje dat. Kód a nástroje jsou anglické. Texty píší AI
agenti a čte je vlastník ([ADR-0036](0036-vetev-pull-request-a-review.md)).

## Rozhodnutí

- Všechno, co se commituje, a každý zápis na GitHub je anglicky.
- Česky jsou texty rozhraní, vize, SDD a ADR. Rozhraní nemá vrstvu překladů.
- První komentář pull requestu je jeho popis česky a mění se s ním.
- Konverzace s agentem je v jazyce uživatele.
- Styl platí pro každý text: dokumentaci, instrukce, komentáře, commity, pull requesty i chat.
  - Co nejméně slov, která ještě drží. Prosté oznamovací věty, bez metafor a řečnických figur.
  - Co platí, ne proč. Důvod jen tam, kde by text bez něj mátl.
  - Žádná vata: rekapitulace, úvodní věty, převyprávění diffu.
  - Ověření se uvádí výsledkem, ne postupem. Žádné tabulky důkazů a vložený výstup nástrojů.
  - Komentář v kódu má řádek nebo dva a jen tam, kde to kód neřekne sám; zdůvodnění patří do
    commitu.

Pravidla nese [writing.md](../../.claude/rules/writing.md).

## Zvažované alternativy

- Popis pull requestu jen anglicky: do
  [#299](https://github.com/vdolek/EvilStock/pull/299); český první komentář přibyl na pokyn
  vlastníka a anglické tělo zůstalo.
- Rozhraní ve více jazycích: repozitář nezapisuje; pravidlo říká, že vrstva překladů není.
- Jiný styl ani důvod stylu repozitář nezapisuje.

## Důsledky

- Pull request má popis dvakrát a oba se musí měnit spolu.
- Český text v kódu jsou jen řetězce rozhraní; druhý jazyk by znamenal projít každou šablonu.
- Pravidlo psaní jmenuje česky jen rozhraní, vizi a SDD; jazyk ADR určuje
  [CLAUDE.md](../../CLAUDE.md).
- Krátký text nenese důvody; ty jsou v ADR ([ADR-0038](0038-urovne-dokumentace.md)).

## Zdroje

- [.claude/rules/writing.md](../../.claude/rules/writing.md),
  [docs/sdd/README.md](../sdd/README.md), [CLAUDE.md](../../CLAUDE.md)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#299](https://github.com/vdolek/EvilStock/pull/299)
