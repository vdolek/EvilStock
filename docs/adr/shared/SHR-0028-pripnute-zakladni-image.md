# SHR-0028: Základní image jsou připnuté na tag a digest; obojí posouvá Renovate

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
- Nový tag i nový digest pod stejným tagem přináší pull request od
  [Renovate](SHR-0040-renovate.md).
- Základní image se navrhuje bez odkladu. Ostatní závislosti odklad mají.
- Řádek `# syntax=docker/dockerfile:1` zůstává na tagu.
- V .NET jmenuje image SDK jediný řádek, fáze `sdk`; další fáze sestavení z ní vycházejí.
- CI pull requestu image [sestaví a spustí](SHR-0007-ci-a-zavislosti.md).

Připnutí na digest a to, že základní image nečekají, rozhodl vlastník. Důvod: registry mimo Docker
Hub nedávají datum vydání, takže by Renovate s odkladem jejich image nenabídl nikdy, a odklad
počítaný od posledního odeslání tagu by nový digest často odesílaného tagu zdržel.

## Zvažované alternativy

- Jen tag verze: platil dřív. Nový základní image přišel s každým sestavením sám, bez pull requestu.
- Odklad i pro základní image: platil dřív.
- Posouvání Dependabotem: platilo dřív.

## Důsledky

- Dvě sestavení téhož commitu mají stejný základ.
- Bezpečnostní oprava základního image přijde jako běžná aktualizace. Nový digest a drobná verze se
  sloučí samy, hlavní verzi slučuje vlastník.
- Týdenní sestavení [`edge`](SHR-0008-image-verze-a-vydani.md) nový základní image nepřináší. Obnoví
  nejvýš balíčky, které `Dockerfile` sám instaluje.
- Čerstvě odeslaný základní image se navrhne a sloučí, i když ještě neměl čas ukázat chybu nebo
  podvržení. CI ověří jen to, že se image sestaví a aplikace odpoví.
- Řádek `# syntax` Renovate čte, ale digest k němu nepřidává. Tag `1` se dál posouvá sám.
- V .NET připíná `global.json` verzi SDK s `rollForward: latestFeature`, takže SDK v image nesmí být
  starší. CI to ověřuje v připnutém image SDK, který spustí bez sítě: pull request, který zvedá
  `global.json`, neprojde, dokud se nesloučí image s tímto SDK.
- Nová hlavní verze SDK potřebuje image i `global.json` v jednom pull requestu, který se otevře
  po zaškrtnutí ([SHR-0041](SHR-0041-kdy-se-otevre-aktualizace.md)). Zaškrtnutý dřív než den po
  vydání může být bez `global.json` a neprojde CI.

## Zdroje

- [Renovate: Docker](https://docs.renovatebot.com/docker/)
- [Renovate: minimumReleaseAge](https://docs.renovatebot.com/configuration-options/#minimumreleaseage)
- [.NET: global.json overview, `rollForward`](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json#rollforward)
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
