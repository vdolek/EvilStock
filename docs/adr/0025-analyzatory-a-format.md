# ADR-0025: Backend hlídají analyzátory Meziantou a Roslynator a formát `dotnet format`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Nález analyzátoru se opravuje, nepotlačuje, a sestavení bere nálezy jako chyby
([SHR-0011](shared/SHR-0011-kod-a-testy.md)). Frontend kontroluje ESLint a Prettier
([SHR-0022](shared/SHR-0022-lint-a-format-typescriptu.md)).

## Rozhodnutí

- Backend překládá s analyzátory .NET, Meziantou a Roslynator.
- Formát C# drží `dotnet format` podle `.editorconfig`; `dotnet r format-check` v CI selže na
  rozdílu.
- Pravidlo analyzátoru, které odporuje konvenci repozitáře, se vypíná v `.editorconfig`, ne
  v kódu; tak je vypnuté IDE0305 ([#242](https://github.com/vdolek/EvilStock/pull/242)).
  Vypnutí RCS1161 určuje [SHR-0020](shared/SHR-0020-enumerace-je-text.md).
- Konvence, kterou nástroj nehlídá, stojí v [code.md](../../.claude/rules/code.md)
  a [csharp.md](../../.claude/rules/csharp.md).

## Zvažované alternativy

Žádná zapsaná není.

## Důsledky

- Rozpor pravidla analyzátoru s konvencí repozitáře je otázka na vlastníka
  ([SHR-0005](shared/SHR-0005-instrukce-pro-ai.md)); agent ho nevyřeší potlačením nálezu.

## Zdroje

- [.claude/rules/code.md](../../.claude/rules/code.md),
  [.claude/rules/app.md](../../.claude/rules/app.md)
- [Directory.Build.props](../../src/Directory.Build.props),
  [.editorconfig](../../src/.editorconfig), [global.json](../../src/global.json)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#173](https://github.com/vdolek/EvilStock/pull/173),
  [#242](https://github.com/vdolek/EvilStock/pull/242)
