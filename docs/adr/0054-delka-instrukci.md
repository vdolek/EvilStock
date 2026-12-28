# ADR-0054: Instrukce pro AI jsou krátká pravidla po oblastech s limitem jen na soubor

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód, dokumentaci i pull requesty píší AI agenti v Claude Code; vlastník zadává, rozhoduje
a schvaluje ([ADR-0036](0036-vetev-pull-request-a-review.md)). Agent začíná každou práci bez
paměti té předchozí: dodrží jen to, co mu repozitář na začátku řekne.

## Rozhodnutí

- `CLAUDE.md` nese jen mapu řešení, příkazy a odkazy na podrobnosti.
- Pravidla jsou v `.claude/rules/`, soubor na oblast. Načítají se sama: pravidla o instrukcích,
  psaní, GitHubu, postupu práce, obrazovkách a testech vždy, pravidla kódu podle cest v hlavičce `paths:`,
  když agent čte soubor z jejich oblasti.
- Pravidlo říká, co dělat, a končí. Neříká, proč vzniklo, kde se vynucuje ani čím je lepší.
  Nenese stav, postup ani historii.
- Pravidlo žije v jednom souboru; ostatní na něj odkazují. Importy `@path` se nepoužívají.
- Co kód ukazuje sám, se do instrukcí nepíše.
- Instrukce nese příkazy, nikdy skripty. Skript leží vedle instrukce, která ho volá.
- Podrobnost potřebná jen občas patří do `docs/**` nebo README a pravidlo na ni odkazuje.
- Soubor má strop 200 řádků, součet strop nemá. Review změny instrukce odpovídá i na otázku, jestli je
  instrukce potřeba.
- Strop hlídá skript v CI a `dotnet r ai-check`
  ([ADR-0026](0026-jedna-sada-kontrol.md)).
- Opakovaný postup s vlastním skriptem je skill; repozitář má jeden, `run-app`
  ([ADR-0037](0037-overeni-v-bezici-aplikaci.md)).
- Vlastní agenty, příkazy ani plánovanou smyčku repozitář nedefinuje.

Pravidla o instrukcích nese [instructions.md](../../.claude/rules/instructions.md).

## Zvažované alternativy

Repozitář alternativu ani důvod jinde nezapisuje. Důvody potvrdil vlastník:

- Jeden dlouhý `CLAUDE.md`: načítá se celý při každé práci. Dělení podle cest drží v kontextu
  agenta jen pravidla oblasti, na které pracuje.
- Pravidla s důvody a historií: byla by delší. Důvod nese commit, pull request a ADR
  ([ADR-0038](0038-urovne-dokumentace.md)).
- 80 řádků na soubor a strop součtu, který zvedal každý nový soubor pravidel: platilo do 2026-12-27.
  Strop byl vyčerpaný a každé schválené pravidlo ho muselo zvednout.

## Důsledky

- Celkovou délku nehlídá nástroj, jen review.
- Proč pravidlo platí, z něj vyčíst nejde; odpověď je v ADR nebo v pull requestu, který ho
  zavedl.
- Pravidlo vázané na cesty agent nevidí, dokud soubor z oblasti neotevře.
- Co nástroj vynutí sám, v instrukcích být nemusí ([ADR-0025](0025-analyzatory-a-format.md)).

## Zdroje

- [CLAUDE.md](../../CLAUDE.md), [.claude/rules/instructions.md](../../.claude/rules/instructions.md),
  [.claude/rules/](../../.claude/rules/)
- [instruction-limits.json](../../.claude/instruction-limits.json),
  [Check-InstructionLimits.ps1](../../.github/scripts/Check-InstructionLimits.ps1),
  [CI.yml](../../.github/workflows/CI.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#18](https://github.com/vdolek/EvilStock/pull/18),
  [#117](https://github.com/vdolek/EvilStock/pull/117),
  [#118](https://github.com/vdolek/EvilStock/pull/118),
  [#120](https://github.com/vdolek/EvilStock/pull/120),
  [#342](https://github.com/vdolek/EvilStock/pull/342),
  [#343](https://github.com/vdolek/EvilStock/pull/343)
