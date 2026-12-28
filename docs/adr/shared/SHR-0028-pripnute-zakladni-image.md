# SHR-0028: Základní image jsou připnuté na tag a digest; obojí posouvá Dependabot

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Základní image v `Dockerfile` byly připnuté na tag verze. Tag může přesunout registr nebo ten, kdo
image spravuje. Co commit sestaví, tak neurčoval jen repozitář.

## Rozhodnutí

- Každý základní image v `Dockerfile` je zapsaný jako `název:tag@sha256:digest`. Digest patří
  indexu pro všechny platformy.
- Nový tag i nový digest pod stejným tagem přináší pull request Dependabota.
- Základní image navrhuje Dependabot bez odkladu, při nejbližším týdenním běhu. Ostatní
  [závislosti](SHR-0007-ci-a-zavislosti.md) mají odklad dál.
- Řádek `# syntax=docker/dockerfile:1` zůstává na tagu.
- V .NET jmenuje image SDK jediný řádek, fáze `sdk`; další fáze sestavení z ní vycházejí.

Připnutí na digest a jeho posouvání Dependabotem rozhodl vlastník. Zrušení odkladu vzešlo z revize
kódu a vybral ho Claude; vlastník ho potvrdil sloučením pull requestu. Důvod: odklad se počítá od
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
- Týdenní sestavení [`edge`](SHR-0008-image-verze-a-vydani.md) nový základní image nepřináší. Obnoví
  nejvýš balíčky, které `Dockerfile` sám instaluje.
- Čerstvě odeslaný základní image se navrhne, i když ještě neměl čas ukázat chybu nebo podvržení.
  CI pull requestu image nesestavuje, posouzení zůstává na vlastníkovi při slučování.
- Změnu samotného digestu Dependabot k 2026-12-28 navrhuje, dokumentace GitHubu ji ale nepopisuje.
  Zdrojový kód Dependabota má přepínač, který ji vypne; zda ho GitHub zapne, není známo. Opravy pod
  stejným tagem by pak přestaly přicházet.
- Řádek `# syntax` Dependabot nečte, zpracovává jen řádky `FROM`. Tag `1` se dál posouvá sám.
- V .NET připíná `global.json` verzi SDK s `rollForward: latestFeature`, takže SDK v image nesmí být
  starší. CI to ověřuje v připnutém image SDK, který spustí bez sítě: pull request, který zvedá
  `global.json`, neprojde, dokud se nesloučí image s tímto SDK.
- Nová hlavní verze SDK potřebuje image i `global.json` v jednom pull requestu, samostatně neprojde
  CI ani jedna změna.

## Zdroje

- [GitHub: Dependabot supported ecosystems and repositories](https://docs.github.com/en/code-security/reference/supply-chain-security/supported-ecosystems-and-repositories)
- [GitHub: Dependabot options reference, `cooldown`](https://docs.github.com/en/code-security/reference/supply-chain-security/dependabot-options-reference#cooldown-)
- [.NET: global.json overview, `rollForward`](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json#rollforward)
- Zdrojový kód Dependabota:
  [popis pro Docker](https://github.com/dependabot/dependabot-core/blob/main/docker/README.md),
  [`update_checker.rb`](https://github.com/dependabot/dependabot-core/blob/main/docker/lib/dependabot/docker/update_checker.rb),
  [`file_parser.rb`](https://github.com/dependabot/dependabot-core/blob/main/docker/lib/dependabot/docker/file_parser.rb)
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
