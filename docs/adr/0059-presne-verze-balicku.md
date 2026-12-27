# ADR-0059: Balíčky npm mají přesné verze

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

`package.json` jmenoval rozsahy verzí a přesnou verzi držel jen zámek. Požadovaná verze Node.js
dovolovala i starší řady, než se kterou se sestavuje.

## Rozhodnutí

- `package.json` jmenuje přesnou verzi každého balíčku. `savePrefix: ''` v `pnpm-workspace.yaml`
  zajistí, že ji tak zapíše i `pnpm add`.
- `engines` žádá Node.js `>=26`, `.node-version` je `26` a `packageManager` jmenuje přesnou verzi pnpm.
- Verze posouvá Dependabot ([ADR-0027](0027-pripnute-verze-a-dependabot.md)).

Pravidlo nese [frontend.md](../../.claude/rules/frontend.md).

## Zvažované alternativy

- Rozsah v `package.json` a přesná verze jen v `pnpm-lock.yaml`: platilo do 2026-12-28. Odvozeno:
  `package.json` pak neříká, co se používá.

## Důsledky

- Každá aktualizace mění i `package.json`.

## Zdroje

- [frontend.md](../../.claude/rules/frontend.md),
  [package.json](../../src/App/EvilStock.App/package.json),
  [pnpm-workspace.yaml](../../src/App/EvilStock.App/pnpm-workspace.yaml)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
