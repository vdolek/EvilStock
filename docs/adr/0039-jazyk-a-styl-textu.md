# ADR-0039: Kód a commity jsou anglicky, dokumentace česky, GitHub dvojjazyčně a text je co nejkratší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace je česká: rozhraní, daně i zdroje dat. Kód a nástroje jsou anglické. Texty píší AI
agenti a čte je vlastník ([ADR-0036](0036-vetev-pull-request-a-review.md)).

## Rozhodnutí

- Anglicky je kód s komentáři, hlášení skriptů, názvy kroků workflow, instrukce pro AI
  (`CLAUDE.md`, `.claude/**`), licence, zprávy commitů a názvy pull requestů a issue.
- Česky je dokumentace a texty rozhraní. Rozhraní nemá vrstvu překladů.
- Popis pull requestu, issue a komentář na GitHubu jsou v obou jazycích: napřed anglicky, pod
  oddělovačem `---` česky. Česká část pull requestu a issue začíná českým názvem jako nadpisem.
- Zpráva commitu na `master` je anglicky; česká část popisu pull requestu do ní nepatří.
- Konverzace s agentem je v jazyce uživatele.
- Styl platí pro každý text: dokumentaci, instrukce, komentáře, commity, pull requesty i chat.
  - Co nejméně slov, která ještě drží. Prosté oznamovací věty, bez metafor a řečnických figur.
  - Co platí, ne proč. Důvod jen v ADR a tam, kde by text bez něj mátl.
  - Žádná vata: rekapitulace, úvodní věty, převyprávění diffu.
  - Ověření se uvádí výsledkem, ne postupem. Žádné tabulky důkazů a vložený výstup nástrojů.
  - Komentář v kódu má řádek nebo dva a jen tam, kde to kód neřekne sám; zdůvodnění patří do
    commitu.

Pravidla nese [writing.md](../../.claude/rules/writing.md). Důvod jazyka uvedl vlastník: kód
a historii Gitu chce mít anglicky a to, co čte každý den, kvůli pohodlí i česky.

## Zvažované alternativy

- Repozitář anglicky a česky jen rozhraní, vize, SDD a ADR: platilo do
  [#342](https://github.com/vdolek/EvilStock/pull/342). Vlastník rozhodl, že česky je i ostatní
  dokumentace; důvod neuvedl.
- Anglický popis pull requestu s českým popisem v prvním komentáři: od
  [#299](https://github.com/vdolek/EvilStock/pull/299) do
  [#342](https://github.com/vdolek/EvilStock/pull/342); česká část je teď v popisu.
- Zprávy commitů a zápisy na GitHub jen česky: historie Gitu by nebyla anglicky.
- Rozhraní ve více jazycích: repozitář nezapisuje; pravidlo říká, že vrstva překladů není.
- Jiný styl ani důvod stylu repozitář nezapisuje.

## Důsledky

- Pull requesty před [#342](https://github.com/vdolek/EvilStock/pull/342) mají popis jen anglicky.
- Každý zápis na GitHub se píše dvakrát a obě části říkají totéž. Šablony pull requestu, issue
  a záznamu review nesou obě části a limit délky platí pro každou zvlášť.
- Anglický text v dokumentaci jsou jen názvy z kódu, příkazy a ustálené termíny.
- Český text v kódu jsou jen řetězce rozhraní; druhý jazyk by znamenal projít každou šablonu.
- Krátký text nenese důvody; ty jsou v ADR ([ADR-0038](0038-urovne-dokumentace.md)).

## Zdroje

- [.claude/rules/writing.md](../../.claude/rules/writing.md),
  [docs/sdd/README.md](../sdd/README.md), [CLAUDE.md](../../CLAUDE.md),
  [pull_request_template.md](../../.github/pull_request_template.md),
  [code_review_template.md](../../.github/code_review_template.md),
  [ISSUE_TEMPLATE](../../.github/ISSUE_TEMPLATE/)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#299](https://github.com/vdolek/EvilStock/pull/299),
  [#342](https://github.com/vdolek/EvilStock/pull/342),
  [#346](https://github.com/vdolek/EvilStock/pull/346)
