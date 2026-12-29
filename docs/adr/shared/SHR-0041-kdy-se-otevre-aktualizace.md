# SHR-0041: Aktualizace čeká den od vydání a nová hlavní verze jazyka nebo frameworku na zaškrtnutí

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-29
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Renovate ([SHR-0040](SHR-0040-renovate.md)) otevíral balíčky po třech dnech od vydání a každou hlavní
verzi kromě PostgreSQL hned. pnpm u nepřímých závislostí čeká jeden den. Přechod na nový jazyk,
framework nebo běhové prostředí bývá samostatná práce.

## Rozhodnutí

- Balíčky, SDK .NET a GitHub Actions Renovate nabídne den od vydání, stejně jako pnpm.
- Základní image a opravy zranitelností z upozornění GitHubu nečekají.
- Zaškrtnutí v Dependency Dashboard otevře aktualizaci bez odkladu. Drobná a opravná se po úspěšné
  CI sloučí sama.
- Hlavní verze jazyka, frameworku, běhového prostředí a PostgreSQL se otevře až po zaškrtnutí: .NET
  s jeho balíčky a image, Node.js, TypeScript, Angular a React. Ostatní hlavní verze, i nástrojů pro
  sestavení, se otevřou hned po odkladu.

## Zvažované alternativy

- Odklad tři dny: platil dřív.
- Tři dny i pro nepřímé závislosti přes pnpm: po čerstvé bezpečnostní opravě by neprošla instalace
  dalších aktualizací.
- Odklad i pro základní image: image z registrů bez data vydání by Renovate nenabídl nikdy.
- Všechny hlavní verze hned: platilo dřív, kromě PostgreSQL.
- Zaškrtnutí i u nástrojů pro sestavení nebo u všech hlavních verzí: vlastník zvolil užší výběr.

## Důsledky

- Podvržené vydání, které se neodhalí do dne, projde až k CI a u drobné verze do `master`.
- Vydání, u kterého Renovate nezná datum, se s odkladem nenabídne.
- Nová závislost, která je framework nebo běhové prostředí, potřebuje řádek v pravidle
  v `renovate.json`.

## Zdroje

- `renovate.json`
- [Renovate: minimumReleaseAge](https://docs.renovatebot.com/configuration-options/#minimumreleaseage)
- [Renovate: dependencyDashboardApproval](https://docs.renovatebot.com/configuration-options/#dependencydashboardapproval)
- [Renovate: vulnerabilityAlerts](https://docs.renovatebot.com/configuration-options/#vulnerabilityalerts)
- [pnpm: minimumReleaseAge](https://pnpm.io/settings#minimumreleaseage)
- Rozhodnutí vlastníka z 2026-12-29, mimo repozitář
