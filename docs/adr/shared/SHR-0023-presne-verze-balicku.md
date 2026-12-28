# SHR-0023: Balíčky npm mají přesné verze a repozitáře stejný Node.js i pnpm

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `typescript`

## Kontext

Někde se zapisovaly přesné verze, jinde rozsahy se zámkem. Požadovaná verze Node.js i pnpm se
lišila.

## Rozhodnutí

- `package.json` jmenuje přesnou verzi každého balíčku. `savePrefix: ''` v `pnpm-workspace.yaml`
  zajistí, že ji tak zapíše i `pnpm add`.
- `engines` žádá Node.js `>=26`, `.node-version` je `26` a `packageManager` je všude stejná verze pnpm.
- Verze posouvá [Renovate](SHR-0040-renovate.md).

## Zvažované alternativy

- Rozsah v `package.json` a přesná verze jen v `pnpm-lock.yaml`: platilo dřív. Odvozeno:
  `package.json` pak neříká, co se používá.

## Důsledky

- Každá aktualizace mění i `package.json`.
- Na starším Node.js instalace varuje.
- Mezi pull requesty Renovate se verze pnpm může v repozitářích na čas rozejít.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
