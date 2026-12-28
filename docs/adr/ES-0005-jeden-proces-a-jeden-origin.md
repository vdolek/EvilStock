# ES-0005: Jeden proces slouží API i frontend ze stejného originu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Architektura
- **Důvod:** doložený

## Kontext

Aplikace má backend v .NET a frontend v Angularu. Nasazuje se jako jeden image
([ES-0036](ES-0036-jeden-predkompilovany-image.md)).

## Rozhodnutí

- Aplikace je monolit. `EvilStock.Host` je jediný spustitelný projekt a kompoziční root.
- Jeden proces obsluhuje `/api/**`, sondy `/health/*` a `/version` a na každé jiné cestě vrací
  `index.html` frontendu.
- Produkční build frontendu se vkládá do `wwwroot` hostu.
- Neznámá cesta pod `/api/` vrací 404 jako JSON, nikdy stránku frontendu.

Podrobnosti nese [SDD-001](../sdd/sdd-001-architektura.md), Běhový model.

## Zvažované alternativy

SDD-001, sekce Rozhodnutí:

- Samostatné služby: platí monolit; hranice drží projekty a testy vrstvení
  ([ES-0006](ES-0006-vrstvy-a-kontraktni-dto.md)).
- Frontend v druhém procesu: platí týž proces, protože je same-origin a bez CORS.

## Důsledky

- CORS není a cookies přihlášení jsou `SameSite=Strict`
  ([ES-0035](ES-0035-ochrana-v-prohlizeci-a-prisne-hlavicky.md)).
- Backend a frontend se vydávají jedním image a nejdou nasadit zvlášť.
- Mimo Development běží host jen z výstupu `dotnet publish`: komprimované statické soubory
  vznikají až v něm.

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [CLAUDE.md](../../CLAUDE.md),
  [.claude/rules/api.md](../../.claude/rules/api.md), [deploy/README.md](../../deploy/README.md)
- [src/EvilStock.Host/Program.cs](../../src/EvilStock.Host/Program.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
