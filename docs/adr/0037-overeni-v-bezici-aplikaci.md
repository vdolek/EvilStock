# ADR-0037: Agent změnu ověřuje ve spuštěné aplikaci přes skill `run-app`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Práce s AI
- **Důvod:** doložený

## Kontext

Agent pracuje v cloudovém kontejneru bez nástrojů projektu, nebo na lokálním stroji. Testy
nehlídají vzhled ([SHR-0011](shared/SHR-0011-kod-a-testy.md)). Ověření může běžet víc zároveň.

## Rozhodnutí

- Hook při startu sezení připraví cloudový kontejner: Docker, .NET SDK podle `global.json`,
  PowerShell, PostgreSQL, balíčky frontendu, obnovení závislostí a vývojový certifikát. Na
  lokálním stroji nedělá nic.
- Aplikaci pro ověření spouští skill `run-app` svým skriptem. Každé spuštění má vlastní port
  a vlastní databázi; skript je umí zase uklidit.
- Skill říká, co po startu ověřit: sondy, 401 bez přihlášení, 404 API jako JSON a přihlášení
  uživatelem ze seedu vývojového nastavení.
- Snímky obrazovek do pull requestu pořizuje skript `pnpm screenshots`.
- Repozitář má jeden skill, `run-app`; vlastní agenty, příkazy ani plánovanou smyčku nedefinuje.

Postup nese skill [run-app](../../.claude/skills/run-app/SKILL.md)
a [docs/visual-proof.md](../visual-proof.md).

## Zvažované alternativy

- Společný pevný port a databáze (`dotnet r run`): zůstává pro ruční vývoj; patří tomu, kdo
  si port vzal první, takže souběžná ověření by si překážela (skill `run-app`).

## Důsledky

- Cloudové sezení je připravené bez ručního kroku.
- Hook obchází omezení sítě kontejneru (SDK bere z image, Docker přes zrcadlo); změna těch
  omezení ho může rozbít.

## Zdroje

- [.claude/skills/run-app/SKILL.md](../../.claude/skills/run-app/SKILL.md),
  [docs/visual-proof.md](../visual-proof.md)
- [session-start.sh](../../.claude/hooks/session-start.sh),
  [Start-EvilStock.ps1](../../.claude/skills/run-app/Start-EvilStock.ps1),
  [launch.json](../../.claude/launch.json)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
