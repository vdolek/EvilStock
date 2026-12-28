# ADR-0037: Agent změnu ověřuje ve spuštěné aplikaci a změněná obrazovka nese snímky

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Práce s AI
- **Důvod:** doložený

## Kontext

Agent pracuje v cloudovém kontejneru bez nástrojů projektu, nebo na lokálním stroji. Testy
nehlídají vzhled ([ADR-0024](0024-co-se-testuje.md)); doložit ho má pull request
([ADR-0036](0036-vetev-pull-request-a-review.md)). Ověření může běžet víc zároveň.

## Rozhodnutí

- Hook při startu sezení připraví cloudový kontejner: Docker, .NET SDK podle `global.json`,
  PowerShell, PostgreSQL, balíčky frontendu, obnovení závislostí a vývojový certifikát. Na
  lokálním stroji nedělá nic.
- Aplikaci pro ověření spouští skill `run-app` svým skriptem. Každé spuštění má vlastní port
  a vlastní databázi; skript je umí zase uklidit.
- Skill říká, co po startu ověřit: sondy, 401 bez přihlášení, 404 API jako JSON a přihlášení
  uživatelem ze seedu vývojového nastavení.
- Pull request, který mění obrazovku, nese snímky každé změněné obrazovky v desktopové
  i mobilní velikosti. Data na snímcích jsou smyšlená. Pořizuje je skript `pnpm screenshots`.
- Snímky nejsou v diffu. Žijí na osiřelé větvi `docs/images` pod číslem pull requestu a popis
  na ně odkazuje adresou vedenou přes větev. Co snímky ukazují a jak v popisu stojí, určuje
  [ADR-0061](0061-snimky-pred-a-po.md).
- Návrhy obrazovek se kreslí mimo repozitář; repozitář předlohy nenese
  ([ADR-0041](0041-plan-navrh-a-rada-pull-requestu.md)).

Postup nese skill [run-app](../../.claude/skills/run-app/SKILL.md)
a [docs/visual-proof.md](../visual-proof.md).

## Zvažované alternativy

- Společný pevný port a databáze (`dotnet r run`): zůstává pro ruční vývoj; patří tomu, kdo
  si port vzal první, takže souběžná ověření by si překážela (skill `run-app`).
- Snímky na vedlejší větvi každého pull requestu: do
  [#125](https://github.com/vdolek/EvilStock/pull/125); platí jedna větev `docs/images`.
- Adresa snímku připnutá na commit: do [#347](https://github.com/vdolek/EvilStock/pull/347); platí
  adresa přes větev. Rozhodl vlastník; důvod neuvedl.
- Statické HTML předlohy obrazovek v repozitáři: do
  [#148](https://github.com/vdolek/EvilStock/pull/148); návrhy se kreslí mimo repozitář
  a pull request nese snímky.

## Důsledky

- Vlastník vidí výsledek v popisu pull requestu na obou velikostech, bez spuštění větve.
- Cloudové sezení je připravené bez ručního kroku.
- Hook obchází omezení sítě kontejneru (SDK bere z image, Docker přes zrcadlo); změna těch
  omezení ho může rozbít.
- Větev `docs/images` roste s každým pull requestem a nikdy se neslučuje.
- Snímek dokládá stav v okamžiku pořízení; po další úpravě se pořizuje znovu. Nový push
  souboru téhož jména obrázek v popisu vymění, popis se nemění a dřívější podoba v něm není.

## Zdroje

- [.claude/skills/run-app/SKILL.md](../../.claude/skills/run-app/SKILL.md),
  [docs/visual-proof.md](../visual-proof.md),
  [.claude/rules/screens.md](../../.claude/rules/screens.md)
- [session-start.sh](../../.claude/hooks/session-start.sh),
  [Start-EvilStock.ps1](../../.claude/skills/run-app/Start-EvilStock.ps1),
  [launch.json](../../.claude/launch.json),
  [push-pr-images.sh](../../.github/scripts/push-pr-images.sh)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#125](https://github.com/vdolek/EvilStock/pull/125),
  [#148](https://github.com/vdolek/EvilStock/pull/148),
  [#347](https://github.com/vdolek/EvilStock/pull/347)
