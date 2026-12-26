# ADR-0039: Texty jsou česky, anglicky jen kód a instrukce pro AI, a text je co nejkratší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace je česká: rozhraní, daně i zdroje dat. Kód a nástroje jsou anglické. Texty píší AI
agenti a čte je vlastník ([ADR-0036](0036-vetev-pull-request-a-review.md)).

## Rozhodnutí

- Anglicky je kód s komentáři, instrukce pro AI (`CLAUDE.md`, `.claude/**`) a licence.
- Česky je všechno ostatní: dokumentace, texty rozhraní, zprávy commitů a každý zápis na
  GitHub. Rozhraní nemá vrstvu překladů.
- Konverzace s agentem je v jazyce uživatele.
- Styl platí pro každý text: dokumentaci, instrukce, komentáře, commity, pull requesty i chat.
  - Co nejméně slov, která ještě drží. Prosté oznamovací věty, bez metafor a řečnických figur.
  - Co platí, ne proč. Důvod jen v ADR a tam, kde by text bez něj mátl.
  - Žádná vata: rekapitulace, úvodní věty, převyprávění diffu.
  - Ověření se uvádí výsledkem, ne postupem. Žádné tabulky důkazů a vložený výstup nástrojů.
  - Komentář v kódu má řádek nebo dva a jen tam, kde to kód neřekne sám; zdůvodnění patří do
    commitu.

Pravidla nese [writing.md](../../.claude/rules/writing.md).

## Zvažované alternativy

- Repozitář anglicky a česky jen rozhraní, vize, SDD a ADR: platilo do
  [#342](https://github.com/vdolek/EvilStock/pull/342). Vlastník rozhodl, že česky je všechno kromě
  kódu s komentáři a instrukcí pro AI; důvod neuvedl.
- Anglický popis pull requestu s českým popisem v prvním komentáři: od
  [#299](https://github.com/vdolek/EvilStock/pull/299) do
  [#342](https://github.com/vdolek/EvilStock/pull/342); popis je česky rovnou.
- Rozhraní ve více jazycích: repozitář nezapisuje; pravidlo říká, že vrstva překladů není.
- Jiný styl ani důvod stylu repozitář nezapisuje.

## Důsledky

- Commity a pull requesty do [#342](https://github.com/vdolek/EvilStock/pull/342) zůstávají anglicky.
- Dokument nebo šablona psaná anglicky před [#342](https://github.com/vdolek/EvilStock/pull/342)
  pravidlu neodpovídá, dokud se nepřeloží.
- Anglický text v dokumentaci jsou jen názvy z kódu, příkazy a ustálené termíny.
- Český text v kódu jsou jen řetězce rozhraní; druhý jazyk by znamenal projít každou šablonu.
- Krátký text nenese důvody; ty jsou v ADR ([ADR-0038](0038-urovne-dokumentace.md)).

## Zdroje

- [.claude/rules/writing.md](../../.claude/rules/writing.md),
  [docs/sdd/README.md](../sdd/README.md), [CLAUDE.md](../../CLAUDE.md)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#299](https://github.com/vdolek/EvilStock/pull/299),
  [#342](https://github.com/vdolek/EvilStock/pull/342)
