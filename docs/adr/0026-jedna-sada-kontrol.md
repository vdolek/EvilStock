# ADR-0026: Jedna sada kontrol běží lokálně i v CI a image vzniká jen z commitu, který prošel

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** CI, verze a závislosti
- **Důvod:** doložený

## Kontext

Změny dělají AI agenti ve vlastních prostředích a vlastník je schvaluje v pull requestu
([ADR-0036](0036-vetev-pull-request-a-review.md)). Agent potřebuje stejný výsledek kontroly,
jaký pak dostane CI.

## Rozhodnutí

- Každá kontrola je skript `dotnet r <název>` v `src/global.json`. `dotnet r ci` je spouští
  všechny v pořadí CI.
- Workflow CI volá tytéž skripty ve stejném pořadí: délka instrukcí, frontend (formát, lint,
  build, testy), formát .NET, build s varováními jako chybami, dokument OpenAPI, migrace, testy,
  end-to-end testy.
- Úplnou branou je CI na GitHubu. Lokálně stačí `dotnet r ci` nebo kontrola, které se změna týká.
- CI běží na každém pull requestu.
- Workflow, který publikuje image, volá CI jako svůj první krok. Z commitu, který neprošel, se
  nic nepublikuje.
- Do `master` se slučuje jen squash; jeden pull request je jeden commit.

Příkazy nese [CLAUDE.md](../../CLAUDE.md), pravidlo
[github.md](../../.claude/rules/github.md).

## Zvažované alternativy

- Kroky CI zapsané ve workflow zvlášť: neplatí; komentář workflow říká, že kroky spouštějí
  skripty `src/global.json` v pořadí skriptu `ci`.
- Opakovat kroky CI ve workflow image: neplatí; workflow CI volá, aby běhy z `master`
  a z release prošly stejnými kroky jako pull request (komentář v `Docker.yml`).
- Jiné způsoby slučování než squash repozitář nezapisuje.

## Důsledky

- Nová kontrola je jeden skript a jeden krok CI; pořadí se drží na obou místech ručně.
- Skripty běží v PowerShellu (`pwsh`); kde není, lokální `dotnet r` neběží a zbývá CI.
- Historie `master` je lineární a commit odkazuje na svůj pull request.
- Vydání se o dobu CI zpozdí, protože image čeká na jeho průchod.

## Zdroje

- [CLAUDE.md](../../CLAUDE.md), [.claude/rules/github.md](../../.claude/rules/github.md),
  [deploy/README.md](../../deploy/README.md)
- [global.json](../../src/global.json), [CI.yml](../../.github/workflows/CI.yml),
  [Docker.yml](../../.github/workflows/Docker.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
