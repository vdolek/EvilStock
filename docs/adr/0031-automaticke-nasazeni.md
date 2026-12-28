# ADR-0031: Publikovaný image se nasazuje sám, průběžný do Stagingu a release do Production

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-22
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem

## Kontext

Image vzniká z každého commitu v `master` a z každého release
([ADR-0053](0053-jeden-predkompilovany-image.md)). Nasazení spravuje jiný repozitář než tento. Nový image se
do něj dostával až s jeho dalším plánovaným během.

## Rozhodnutí

- Aplikace zná prostředí Production, Staging a Development; určuje ho
  `ASPNETCORE_ENVIRONMENT` a bez něj platí Production. Staging se chová jako Production,
  Development je jen pro vývoj.
- Mimo Production aplikace název prostředí ukazuje. Nesou ho všechny exportované logy a trasy
  ([ADR-0032](0032-opentelemetry.md)).
- Po publikaci image spustí workflow tohoto repozitáře nasazení v repozitáři, který nasazení
  spravuje: `edge` jde do Stagingu, release do Production.
- Release vydává vlastník, když chce nasadit do Production. Vydání je schválením; nasazení po
  něm běží samo, bez dalšího potvrzení.
- Workflow k tomu potřebuje token omezený na spouštění workflow v onom repozitáři. Kde je uložený
  a kdo ho smí použít, určuje [ADR-0063](0063-token-nasazeni-v-prostredi.md).

Podrobnosti nese [SDD-001](../sdd/sdd-001-architektura.md), Prostředí, a
[deploy/README.md](../../deploy/README.md), Tagy v registru a Stack Compose.

## Zvažované alternativy

- Čekat na plánovaný běh nástroje, který hlídá nové verze image: nová verze se nasadila až
  s ním ([#332](https://github.com/vdolek/EvilStock/pull/332)).
- Spustit ten nástroj hned po publikaci: platilo jeden den; může čerstvý image minout
  ([#334](https://github.com/vdolek/EvilStock/pull/334)).
- Další schválení před nasazením do Production: neplatí. Vlastník bere vydání release jako
  schválení a nasazení po něm chce automaticky.
- Jen Production: neplatí. Staging je proto, aby se nové funkce zkoušely na oddělených datech
  a nezasahovalo se do produkčních, která se skutečně používají (potvrdil vlastník).

## Důsledky

- Sloučení do `master` se nasadí do Stagingu bez dalšího kroku; do Production se změna dostane
  jen vydáním release.
- Publikace image a jeho nasazení jsou dva workflow. Selhání druhého publikovaný image
  neovlivní; chybějící nebo prošlý token ho zastaví.
- Migrace se aplikují při startu ([ADR-0008](0008-stav-jen-v-postgresql.md)); Staging tak
  dostane migraci s každým commitem. Návrat ke starší verzi po migraci se neřeší
  ([ADR-0047](0047-bez-dohledu-a-navratu-verze.md)).
- Kde a na čem nasazení běží, tento repozitář nepopisuje; nese jen vzorový stack.

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [SDD-002](../sdd/sdd-002-vzhled.md),
  [deploy/README.md](../../deploy/README.md)
- PR [#332](https://github.com/vdolek/EvilStock/pull/332),
  [#333](https://github.com/vdolek/EvilStock/pull/333),
  [#334](https://github.com/vdolek/EvilStock/pull/334)
