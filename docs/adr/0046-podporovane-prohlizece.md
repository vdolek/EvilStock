# ADR-0046: Podporují se poslední verze Chrome, Edge a Safari a přístupnost se neřeší

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Frontend a UI
- **Důvod:** odvozený

## Kontext

Aplikace se používá na počítači i v telefonu ([ADR-0019](0019-desktop-a-mobil-rovnocenne.md)).
Které prohlížeče podporuje a zda řeší přístupnost, zapsané nebylo.

## Rozhodnutí

- Podporují se poslední verze Chrome, Edge a Safari, včetně Safari na iPhonu.
- Testy v prohlížeči běží jen v Chromiu ([ADR-0024](0024-co-se-testuje.md)).
- Přístupnost se neřeší; aplikace nemusí splňovat žádné její požadavky.
- Výkon se neměří.

## Zvažované alternativy

- Základ přístupnosti (klávesnice, popisky, kontrast): neplatí. Aplikace není určená lidem, kteří
  přístupnost potřebují (řekl vlastník).

K ostatnímu vlastník alternativu ani důvod neuvedl. Odvozeno:

- Testy i ve WebKitu: delší CI a další prohlížeč k údržbě.
- Měření výkonu v CI: potřebovalo by data a stabilní prostředí.

## Důsledky

- Chybu, která je jen v Safari, testy nezachytí; ukáže ji až použití.
- Zpomalení CI neukáže. Trvání jednotlivého požadavku nese log
  ([ADR-0033](0033-co-se-loguje.md)).

## Zdroje

- [playwright.config.ts](../../src/App/EvilStock.App/playwright.config.ts)
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
