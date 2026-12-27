# ADR-0024: Testy hlídají pravidla a logiku, databázové běží na skutečném PostgreSQL

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem

## Kontext

Kód píší AI agenti a vlastník ho schvaluje v pull requestu
([ADR-0036](0036-vetev-pull-request-a-review.md)). Logika stojí na dotazech do PostgreSQL
a na jeho typech, omezeních a zámcích ([ADR-0008](0008-stav-jen-v-postgresql.md),
[ADR-0011](0011-konvence-schematu.md)).

## Rozhodnutí

- Test hlídá: pravidlo vrstvení nebo konvenci, kterou nehlídá analyzátor; záruku hostu
  (bezpečnostní hlavičky, 404 API, sondy); netriviální logiku; chování databáze; opravenou chybu.
- Test nikdy nehlídá značky, třídy CSS, texty ani rozvržení pro ně samé, průchozí čtení a zápis,
  mapování DTO ani to, co vynutí překladač, analyzátor nebo lint.
- Jedno chování se testuje na jedné vrstvě.
- Test, který sahá na databázi, běží na PostgreSQL v kontejneru, nikdy na falešném `DbContext`.
  Čisté pravidlo se testuje bez databáze.
- Test celého hostu běží přes `WebApplicationFactory`.
- Každá stránka má jeden kouřový test vykreslení a test každé logiky, kterou vlastní; hledá
  podle role a názvu.
- Playwright pokrývá jen to, co ukáže až publikovaný host: CSP, návrat na `index.html`, tok
  přes stránky. Běží v desktopovém a mobilním projektu.
- Změna chování v kategorii, kterou pravidlo jmenuje, nese test
  ([tests.md](../../.claude/rules/tests.md)).

Pravidla nese [tests.md](../../.claude/rules/tests.md)
a [test-tools.md](../../.claude/rules/test-tools.md), nástroje
[SDD-001](../sdd/sdd-001-architektura.md), Technologie.

## Zvažované alternativy

Repozitář alternativu ani důvod jinde nezapisuje. Důvody potvrdil vlastník:

- Falešný `DbContext` nebo databáze v paměti: neověří dotaz, omezení, enumeraci ani zámek
  PostgreSQL, na kterých logika stojí.
- Cíl pokrytí nebo testy značek a textů: testy by se měnily s každou úpravou vzhledu a
  nehlídaly by pravidlo.

## Důsledky

- Testy backendu potřebují Docker; běží déle než testy nad falešnou databází.
- Pokrytí se neměří a cíl nemá.
- Co do vyjmenovaných kategorií nepatří, test nemá; chybu vzhledu zachytí jen snímky
  v pull requestu ([ADR-0037](0037-overeni-v-bezici-aplikaci.md)).
- Závislosti mezi projekty hlídá `LayerTests` ([ADR-0007](0007-vrstvy-a-kontraktni-dto.md)).

## Zdroje

- [.claude/rules/tests.md](../../.claude/rules/tests.md),
  [.claude/rules/test-tools.md](../../.claude/rules/test-tools.md),
  [SDD-001](../sdd/sdd-001-architektura.md)
- [LayerTests.cs](../../src/Tests/EvilStock.Tests/Architecture/LayerTests.cs),
  [TestDatabase.cs](../../src/Tests/EvilStock.Tests/Data/TestDatabase.cs),
  [EvilStockHost.cs](../../src/Tests/EvilStock.Tests/Hosting/EvilStockHost.cs),
  [playwright.config.ts](../../src/App/EvilStock.App/playwright.config.ts)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
