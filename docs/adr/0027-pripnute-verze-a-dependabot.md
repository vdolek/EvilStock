# ADR-0027: Verze nástrojů a závislostí jsou připnuté a aktualizuje je Dependabot

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace stojí na nejnovějších verzích .NET, Angularu a PostgreSQL. Sestavuje se lokálně,
v CI a v image.

## Rozhodnutí

- Verzi .NET SDK připíná `src/global.json`, verzi pnpm `packageManager`, verzi Node.js
  `.node-version`. CI je bere odtud; image má základní image v `Dockerfile`,
  připnuté na tag a digest ([ADR-0064](0064-pripnute-zakladni-image.md)).
- Verze balíčků NuGet jsou na jednom místě, v `Directory.Packages.props`. Frontend má
  zamčený `pnpm-lock.yaml` a instaluje se z něj. Zápis verzí v `package.json` určuje
  [ADR-0059](0059-presne-verze-balicku.md).
- Akce ve workflow jsou připnuté na commit, s verzí v komentáři.
- Dependabot hlídá NuGet, .NET SDK, npm, GitHub Actions a základní image Dockeru. Běží týdně,
  v pondělí ráno.
- Drobné a opravné aktualizace přicházejí jedním pull requestem za ekosystém. Velká verze má
  vlastní pull request; svázané balíčky jdou spolu.
- Nová verze se nabídne až sedm dní po vydání. Bezpečnostní aktualizace a základní image
  ([ADR-0064](0064-pripnute-zakladni-image.md)) se neodkládají.
- Novou závislost smí agent přidat sám, když je aktivně spravovaná a široce používaná. O jiné
  rozhoduje předem vlastník ([code.md](../../.claude/rules/code.md)).

## Zvažované alternativy

- Rozhodnutí vlastníka o každé závislosti: platilo do
  [#13](https://github.com/vdolek/EvilStock/pull/13); platí jen pro závislost, která není
  aktivně spravovaná a široce používaná.
- Pull request za každou aktualizaci: do
  [#59](https://github.com/vdolek/EvilStock/pull/59); platí skupina za ekosystém.
- Automatické sloučení aktualizací: zapsané není; pull requesty Dependabotu slučuje vlastník
  jako každé jiné ([ADR-0036](0036-vetev-pull-request-a-review.md)).

Proč jsou verze připnuté a proč nová verze čeká sedm dní, repozitář jinde neříká. Důvod
potvrdil vlastník: lokální sestavení, CI a image mají dát totéž a čerstvě vydaná verze má čas
ukázat chybu nebo podvržený balíček, než se sem dostane.

## Důsledky

- Velká verze je vědomý krok: mění `global.json` i tag image, případně `.node-version`
  i `Dockerfile` ([CLAUDE.md](../../CLAUDE.md)).
- Balíčky, SDK a akce přicházejí sedm dní po vydání (#59, Risks).
- Aktualizace prochází stejnou sadou kontrol jako každá změna
  ([ADR-0026](0026-jedna-sada-kontrol.md)).
- Připnutá akce se nezmění pod rukama; novou verzi přináší Dependabot
  ([#263](https://github.com/vdolek/EvilStock/pull/263)).

## Zdroje

- [CLAUDE.md](../../CLAUDE.md), [.claude/rules/code.md](../../.claude/rules/code.md)
- [global.json](../../src/global.json),
  [Directory.Packages.props](../../src/Directory.Packages.props),
  [package.json](../../src/App/EvilStock.App/package.json),
  [dependabot.yml](../../.github/dependabot.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#13](https://github.com/vdolek/EvilStock/pull/13),
  [#59](https://github.com/vdolek/EvilStock/pull/59),
  [#263](https://github.com/vdolek/EvilStock/pull/263)
