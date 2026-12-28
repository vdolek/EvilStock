# ES-0024: Každá kontrola je skript `dotnet r` a CI volá tytéž skripty

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** CI, verze a závislosti
- **Důvod:** doložený

## Kontext

Agent potřebuje stejný výsledek kontroly, jaký pak dostane CI. CI je úplná brána
([SHR-0002](shared/SHR-0002-pull-requesty-review-a-slucovani.md)) a image se publikuje jen po jejím
úspěchu ([SHR-0007](shared/SHR-0007-ci-a-zavislosti.md)).

## Rozhodnutí

- Každá kontrola je skript `dotnet r <název>` v `src/global.json`. `dotnet r ci` je spouští
  všechny v pořadí CI.
- Workflow CI volá tytéž skripty ve stejném pořadí: délka instrukcí, odkazy na ADR, frontend
  (formát, lint, build, testy), formát .NET, build s varováními jako chybami, dokument OpenAPI, migrace, testy,
  end-to-end testy.
- Délku instrukcí hlídá `dotnet r ai-check`, odkazy na ADR `dotnet r adr-check`.

Příkazy nese [CLAUDE.md](../../CLAUDE.md).

## Zvažované alternativy

- Kroky CI zapsané ve workflow zvlášť: neplatí; komentář workflow říká, že kroky spouštějí
  skripty `src/global.json` v pořadí skriptu `ci`.

## Důsledky

- Nová kontrola je jeden skript a jeden krok CI; pořadí se drží na obou místech ručně.
- Skripty běží v PowerShellu (`pwsh`); kde není, lokální `dotnet r` neběží a zbývá CI.

## Zdroje

- [CLAUDE.md](../../CLAUDE.md), [global.json](../../src/global.json),
  [CI.yml](../../.github/workflows/CI.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
