# ADR-0047: Dohled, upozornění ani návrat ke starší verzi po migraci se zatím neřeší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Nasazení a provoz
- **Důvod:** odvozený

## Kontext

Aplikace má sondy, logy a trasy ([ADR-0032](0032-opentelemetry.md)), ale nic je samo nesleduje.
Migrace databáze se aplikují při startu nové verze ([ADR-0031](0031-automaticke-nasazeni.md)).

## Rozhodnutí

- Dohled nad běžící aplikací a upozornění na výpadek nebo chybu nejsou.
- Postup návratu ke starší verzi po migraci databáze není.
- Obojí platí zatím; změna je nové ADR.

## Zvažované alternativy

Vlastník alternativu ani důvod neuvedl. Odvozeno: aplikaci používá její vlastník
([ADR-0002](0002-osobni-evidence-investic.md)) a výpadku si všimne sám.

## Důsledky

- Výpadek a neúspěšné stahování na pozadí se poznají až při použití aplikace nebo v logu.
- Starší image proti databázi po migraci nemusí fungovat. Chyba ve vydané verzi se opravuje novou
  verzí.

## Zdroje

- [deploy/README.md](../../deploy/README.md), Sondy, Více instancí a Telemetrie
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
