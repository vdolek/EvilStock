# SHR-0007: CI má nejmenší oprávnění a akce připnuté na commit, závislosti hlídá Dependabot

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Workflow mají přístup k tokenům a publikují image. Aktualizace chodily po jedné a navzájem se
rozbíjely.

## Rozhodnutí

- CI běží na každém pull requestu bez ohledu na cílovou větev. Publikace image ji volá a sestaví
  image jen po jejím úspěchu.
- Výchozí oprávnění workflow je `contents: read`. Vyšší má jen job, který ho potřebuje; zápis do
  `packages`, `attestations` a `id-token` jen ten, který publikuje. Token po checkoutu nezůstává.
- Každá akce je připnutá na commit, s verzí v komentáři.
- Verze nástrojů určují soubory repozitáře a CI je bere odtud. Závislosti se instalují ze zámku,
  aby lokální sestavení, CI a image daly totéž. V .NET jsou verze balíčků NuGet na jednom místě,
  v `Directory.Packages.props`.
- Dependabot běží v pondělí v 6:00 a hlídá balíčky, základní image a GitHub Actions, v .NET i SDK.
  Novou verzi nabídne po sedmi dnech, aby měla čas ukázat chybu nebo podvržený balíček. Bezpečnostní
  aktualizace a základní image odklad nemají.
- Drobné a opravné verze jdou jedním pull requestem za ekosystém, velké zvlášť; těsně svázané
  balíčky spolu.
- Základní image jsou připnuté na digest a mění je pull request Dependabotu. Týdenní sestavení
  `edge` jejich opravy nepřináší.
- Aktualizace slučuje vlastník.
- AI smí sama přidat závislost, která je udržovaná a široce používaná. O jiné rozhoduje vlastník
  předem ([SHR-0036](SHR-0036-vyber-knihoven-nastroju-a-image.md)).

## Zvažované alternativy

- Akce připnuté na tag verze: platilo dřív. Odvozeno: tag může její autor přesunout.
- Pull request za každou aktualizaci: měnily stejný zámkový soubor a rozbíjely se navzájem.
- Automatické sloučení po zelené CI: odloženo.
- Rozhodnutí vlastníka o každé závislosti: platilo dřív.
- Kroky CI zopakované ve workflow pro image: `master` i vydání by neprošly zaručeně stejnými kroky.

## Důsledky

- Verze akcí se v repozitářích na čas liší; kontrola shody je proto neporovnává.
- Čerstvá oprava, která není bezpečnostní, přijde až za týden.
- Skupinový pull request spojuje nesouvisející balíčky; selže-li kvůli jednomu, stojí všechny.

## Zdroje

- `.github/workflows/`, `.github/dependabot.yml`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
