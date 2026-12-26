# ADR-0025: Styl a kvalitu kódu drží analyzátory, lint a formátovač a nález se nepotlačuje

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód píší AI agenti podle pravidel repozitáře ([ADR-0034](0034-instrukce-pro-ai.md)). Pravidlo
v textu agent dodrží, jen když ho načte; nástroj selže vždy.

## Rozhodnutí

- Backend překládá s analyzátory .NET, Meziantou a Roslynator. `dotnet r build` bere varování
  jako chyby.
- Formát C# drží `dotnet format` podle `.editorconfig`; `dotnet r format-check` v CI selže na
  rozdílu.
- Frontend má přísný TypeScript, ESLint s typovými pravidly a Prettier. Konfigurace lintu
  v souboru je zakázaná.
- Nález analyzátoru nebo lintu se opraví v kódu. Nepotlačuje se a pravidlo se kvůli zelenému
  buildu nezmírňuje.
- Pravidlo analyzátoru, které odporuje konvenci repozitáře, se vypíná v `.editorconfig`, ne
  v kódu; tak je vypnuté IDE0305 ([#242](https://github.com/vdolek/EvilStock/pull/242))
  a RCS1161 ([#173](https://github.com/vdolek/EvilStock/pull/173)).
- Konvence, kterou nástroj nehlídá, stojí v [code.md](../../.claude/rules/code.md)
  a [csharp.md](../../.claude/rules/csharp.md).

## Zvažované alternativy

Repozitář alternativu ani důvod jinde nezapisuje. Důvod potvrdil vlastník: konvenci, kterou
vynutí nástroj, nemusí nést instrukce ani ji hlídat review; délka instrukcí má strop
([ADR-0034](0034-instrukce-pro-ai.md)).

## Důsledky

- Varování neexistují: build buď projde, nebo selže.
- Nová verze analyzátoru může přinést nové nálezy; aktualizace přichází jako pull request
  Dependabotu a projde stejnými kontrolami ([ADR-0027](0027-pripnute-verze-a-dependabot.md)).
- Rozpor pravidla analyzátoru s konvencí repozitáře je otázka na vlastníka
  ([ADR-0035](0035-instrukce-drzi-vlastnik.md)); agent ho nevyřeší potlačením nálezu.

## Zdroje

- [.claude/rules/code.md](../../.claude/rules/code.md),
  [.claude/rules/app.md](../../.claude/rules/app.md)
- [Directory.Build.props](../../src/Directory.Build.props),
  [.editorconfig](../../src/.editorconfig), [global.json](../../src/global.json),
  [eslint.config.ts](../../src/App/EvilStock.App/eslint.config.ts)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#18](https://github.com/vdolek/EvilStock/pull/18),
  [#173](https://github.com/vdolek/EvilStock/pull/173),
  [#242](https://github.com/vdolek/EvilStock/pull/242)
