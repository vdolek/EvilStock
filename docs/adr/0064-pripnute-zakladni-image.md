# ADR-0064: Základní image jsou připnuté na tag a digest; obojí posouvá Dependabot

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

Základní image v `Dockerfile` byly připnuté na tag verze
([ADR-0027](0027-pripnute-verze-a-dependabot.md)).
Tag může přesunout registr nebo ten, kdo image spravuje. Co commit sestaví, tak neurčoval jen
repozitář.

## Rozhodnutí

- Každý základní image v `Dockerfile` je zapsaný jako `název:tag@sha256:digest`. Digest patří
  indexu pro všechny platformy.
- Image SDK jmenuje jediný řádek, fáze `sdk`. Fáze `projects` a `build` z ní vycházejí.
- Nový tag i nový digest pod stejným tagem přináší pull request Dependabota.
- Základní image navrhuje Dependabot bez odkladu, při nejbližším týdenním běhu. Ostatní závislosti
  mají odklad dál ([ADR-0027](0027-pripnute-verze-a-dependabot.md)).
- Řádek `# syntax=docker/dockerfile:1` zůstává na tagu.

Připnutí na digest a jeho posouvání Dependabotem rozhodl vlastník. Zrušení odkladu vzešlo z revize
kódu a vybral ho Claude; vlastník ho potvrzuje sloučením pull requestu. Důvod: odklad se počítá od
posledního odeslání tagu, takže nový digest často odesílaného tagu by přišel pozdě nebo nikdy.

## Zvažované alternativy

- Jen tag verze: platil do tohoto rozhodnutí. Nový základní image přišel s každým sestavením sám,
  bez pull requestu.
- Odklad sedm dní i pro základní image: platil do tohoto rozhodnutí.

## Důsledky

- Dvě sestavení téhož commitu mají stejný základ.
- Bezpečnostní oprava základního image se do image dostane, až vlastník sloučí pull request
  Dependabota. Bezpečnostní aktualizace Dependabot pro Docker nepodporuje, oprava přichází jako
  běžná aktualizace verze.
- Týdenní sestavení `edge` ([ADR-0053](0053-jeden-predkompilovany-image.md)) nový základní image
  nepřináší. Obnoví jen balíčky, které poslední fáze instaluje přes `apk add`.
- `src/global.json` připíná verzi SDK s `rollForward: latestFeature`, takže SDK v image nesmí být
  starší. CI to ověřuje v připnutém image SDK: pull request, který zvedá `global.json`, neprojde, dokud
  se nesloučí image s tímto SDK.
- Nová hlavní verze SDK potřebuje image i `global.json` v jednom pull requestu: `latestFeature` přijme jen
  SDK stejné hlavní a vedlejší verze, takže samostatně neprojde CI ani jedna změna.
- Čerstvě odeslaný základní image se navrhne, i když ještě neměl čas ukázat chybu nebo podvržení.
  CI pull requestu image nesestavuje, navržený image SDK jen spustí bez přístupu k síti a ověří verzi.
  Posouzení zůstává na vlastníkovi při slučování.
- Změnu samotného digestu Dependabot k 2026-12-28 navrhuje, dokumentace GitHubu ji ale nepopisuje.
  Zdrojový kód Dependabota má přepínač, který ji vypne; zda ho GitHub zapne, není známo. Opravy pod
  stejným tagem by pak přestaly přicházet.
- Řádek `# syntax` Dependabot nečte, zpracovává jen řádky `FROM`. Tag `1` se dál posouvá sám.

## Zdroje

- [Dockerfile](../../Dockerfile), [dependabot.yml](../../.github/dependabot.yml),
  [weekly-edge.yml](../../.github/workflows/weekly-edge.yml),
  [global.json](../../src/global.json), [CI.yml](../../.github/workflows/CI.yml)
- [GitHub: Dependabot supported ecosystems and repositories](https://docs.github.com/en/code-security/reference/supply-chain-security/supported-ecosystems-and-repositories)
- [GitHub: Dependabot options reference, `cooldown`](https://docs.github.com/en/code-security/reference/supply-chain-security/dependabot-options-reference#cooldown-)
- [.NET: global.json overview, `rollForward`](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json#rollforward)
- Zdrojový kód Dependabota:
  [popis pro Docker](https://github.com/dependabot/dependabot-core/blob/main/docker/README.md),
  [`update_checker.rb`](https://github.com/dependabot/dependabot-core/blob/main/docker/lib/dependabot/docker/update_checker.rb),
  [`file_parser.rb`](https://github.com/dependabot/dependabot-core/blob/main/docker/lib/dependabot/docker/file_parser.rb)
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
