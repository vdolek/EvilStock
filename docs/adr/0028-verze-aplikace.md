# ADR-0028: Verzi určuje tag release a aplikace ji ukazuje komukoli

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-25
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem

## Kontext

Image vzniká z každého commitu v `master` i z release ([ADR-0053](0053-jeden-predkompilovany-image.md))
a nasazuje se sám do dvou prostředí ([ADR-0031](0031-automaticke-nasazeni.md)). Z běžící
aplikace nešlo poznat, které sestavení běží.

## Rozhodnutí

- Verzi release určuje jeho tag `vX.Y.Z`. Do sestavení ji předává build image, ne soubor
  v repozitáři.
- Jiné publikované sestavení nese poslední release a počet commitů od něj, například
  `1.2.3-edge.4`. Lokální sestavení je `0.0.0`.
- `GET /version` vrací verzi, commit, jeho datum a datum sestavení. Přihlášení nevyžaduje a je
  mimo `/api`.
- Aplikace verzi ukazuje, na desktopu na každé stránce, a otevře okno s údaji o sestavení.

Pravidla nese [SDD-001](../sdd/sdd-001-architektura.md), Verze,
[SDD-002](../sdd/sdd-002-vzhled.md), Desktop a mobil, a
[deploy/README.md](../../deploy/README.md), Tagy v registru.

## Zvažované alternativy

Repozitář alternativu ani důvod jinde nezapisuje. Důvody potvrdil vlastník:

- Verze v souboru repozitáře: každý release by byl commit navíc a pull requesty by se o soubor
  přely.
- `/version` jen přihlášenému: verzi čte i nasazení a kontrola zvenčí, které přihlášení nemají.

## Důsledky

- Release je jen tag a GitHub Release; žádný commit se kvůli verzi nedělá.
- Verzi běžícího sestavení zná každý, kdo se k aplikaci dostane.
- Release vydává vlastník, když chce nasadit do Production
  ([ADR-0031](0031-automaticke-nasazeni.md)). Kdy se zvedá která část verze, zapsané není.
- Sestavení mimo workflow verzi nezná.

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [SDD-002](../sdd/sdd-002-vzhled.md),
  [SDD-003](../sdd/sdd-003-prihlaseni.md), [deploy/README.md](../../deploy/README.md)
- [Docker.yml](../../.github/workflows/Docker.yml), [Dockerfile](../../Dockerfile)
- PR [#336](https://github.com/vdolek/EvilStock/pull/336),
  [#341](https://github.com/vdolek/EvilStock/pull/341)
