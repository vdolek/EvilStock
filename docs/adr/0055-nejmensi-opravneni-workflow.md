# ADR-0055: Workflow běží s nejmenšími oprávněními

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

Workflow mají přístup k tokenu repozitáře a publikují image.

## Rozhodnutí

- Workflow má jen oprávnění, která potřebuje. Kde potřebují jednotlivé úlohy různá, nese je úloha.
- Volané workflow dostane nejvýš to, co mu dá volající.
- Token po checkoutu nezůstává (`persist-credentials: false`).

Připnutí akcí na commit určuje [ADR-0027](0027-pripnute-verze-a-dependabot.md).

## Zvažované alternativy

Žádná zapsaná není.

## Důsledky

- Nový krok, který potřebuje další oprávnění, ho musí v úloze vyjmenovat.

## Zdroje

- [CI.yml](../../.github/workflows/CI.yml), [Docker.yml](../../.github/workflows/Docker.yml),
  [weekly-edge.yml](../../.github/workflows/weekly-edge.yml),
  [docker-home.yml](../../.github/workflows/docker-home.yml),
  [pr-state.yml](../../.github/workflows/pr-state.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
