# ES-0029: Instrukce pro AI jsou krátká pravidla po oblastech se stropem délky

- **Stav:** Nahrazeno SHR-0019
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód, dokumentaci i pull requesty píší AI agenti v Claude Code; vlastník zadává, rozhoduje
a schvaluje ([SHR-0002](../shared/SHR-0002-pull-requesty-review-a-slucovani.md)). Agent
začíná každou práci bez paměti té předchozí: dodrží jen to, co mu repozitář na začátku řekne.

## Rozhodnutí

- `CLAUDE.md` nese jen mapu řešení, příkazy a odkazy na podrobnosti.
- Pravidla jsou v `.claude/rules/`, soubor na oblast. Načítají se sama: pravidla o instrukcích,
  psaní, GitHubu, postupu práce, obrazovkách a testech vždy, pravidla kódu podle cest v hlavičce
  `paths:`, když agent čte soubor z jejich oblasti.
- Pravidlo říká, co dělat, a končí. Neříká, proč vzniklo, kde se vynucuje ani čím je lepší.
  Nenese stav, postup ani historii.
- Pravidlo žije v jednom souboru; ostatní na něj odkazují. Importy `@path` se nepoužívají.
- Co kód ukazuje sám, se do instrukcí nepíše.
- Instrukce nese příkazy, nikdy skripty. Skript leží vedle instrukce, která ho volá.
- Podrobnost potřebná jen občas patří do `docs/**` nebo README a pravidlo na ni odkazuje.
- Délka má strop: 80 řádků na soubor a součet přes `CLAUDE.md` a `.claude/**/*.md`. Nový soubor
  pravidel zvedá součet o svou délku; jinak se kvůli stropu zkracuje jinde a strop se nezvedá.
- Strop hlídá skript v CI a `dotnet r ai-check`
  ([ES-0024](../ES-0024-jedna-sada-kontrol.md)).
- Opakovaný postup s vlastním skriptem je skill; repozitář má jeden, `run-app`
  ([ES-0030](../ES-0030-overeni-v-bezici-aplikaci.md)).
- Vlastní agenty, příkazy ani plánovanou smyčku repozitář nedefinuje.

Pravidla o instrukcích nese [instructions.md](../../../.claude/rules/instructions.md).

## Zvažované alternativy

Repozitář alternativu ani důvod jinde nezapisuje. Důvody potvrdil vlastník:

- Jeden dlouhý `CLAUDE.md`: načítá se celý při každé práci. Dělení podle cest drží v kontextu
  agenta jen pravidla oblasti, na které pracuje.
- Pravidla s důvody a historií: byla by delší. Důvod nese commit, pull request a ADR
  ([ES-0031](../ES-0031-urovne-dokumentace.md)).
- Instrukce bez stropu: rostly by s každou opravou; strop nutí nové pravidlo vyvážit škrtem.

## Důsledky

- Nové pravidlo má cenu: nový soubor, nebo škrt jinde.
- Proč pravidlo platí, z něj vyčíst nejde; odpověď je v ADR nebo v pull requestu, který ho
  zavedl.
- Pravidlo vázané na cesty agent nevidí, dokud soubor z oblasti neotevře.
- Strop součtu byl při založení 352 řádků. Zvedl se třikrát s pravidlem logování
  ([#117](https://github.com/vdolek/EvilStock/pull/117),
  [#118](https://github.com/vdolek/EvilStock/pull/118),
  [#120](https://github.com/vdolek/EvilStock/pull/120)), jednou s pravidly postupu práce
  a security review ([#342](https://github.com/vdolek/EvilStock/pull/342)) na pokyn vlastníka
  a jednou s pravidlem o štítcích ([#343](https://github.com/vdolek/EvilStock/pull/343)).
  Za růst existujícího souboru se zvedl čtyřikrát. Na 427 řádků ho 2026-12-26 zvedla pravidla,
  která vlastník schválil najednou.
- Co nástroj vynutí sám, v instrukcích být nemusí ([ES-0023](../ES-0023-analyzatory-a-format.md)).

## Zdroje

- [CLAUDE.md](../../../CLAUDE.md),
  [.claude/rules/instructions.md](../../../.claude/rules/instructions.md),
  [.claude/rules/](../../../.claude/rules/)
- [instruction-limits.json](../../../.claude/instruction-limits.json),
  [Check-InstructionLimits.ps1](../../../.github/scripts/Check-InstructionLimits.ps1),
  [CI.yml](../../../.github/workflows/CI.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#18](https://github.com/vdolek/EvilStock/pull/18),
  [#117](https://github.com/vdolek/EvilStock/pull/117),
  [#118](https://github.com/vdolek/EvilStock/pull/118),
  [#120](https://github.com/vdolek/EvilStock/pull/120),
  [#342](https://github.com/vdolek/EvilStock/pull/342),
  [#343](https://github.com/vdolek/EvilStock/pull/343)
