# SHR-0016: Podporují se poslední verze Chrome, Edge a Safari, přístupnost se neřeší

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `web-ui`

## Kontext

[SHR-0038](superseded/SHR-0038-prohlizece-a-pristupnost.md) požadovalo základ přístupnosti. Vlastník
toto rozhodnutí vzal zpět, když viděl návrhy úprav, které z něj vyšly.

## Rozhodnutí

- Podporují se poslední verze Chrome, Edge a Safari, i na iPhonu. Funkci, kterou mají všechny tři,
  lze použít.
- Testy v prohlížeči běží jen v Chromiu.
- Aplikace nemusí splňovat žádnou přístupnost. Nenavrhují se kvůli ní úpravy a review ji nehlásí.
- Výkon se v CI neměří.

## Zvažované alternativy

- Základ přístupnosti (klávesnice, popisky, kontrast): platil dřív. Aplikace nejsou určené lidem,
  kteří ho potřebují.
- Testy i ve WebKitu: vlastník zvolil jen Chromium, důvod zapsaný není.

## Důsledky

- Chybu, která nastane jen v Safari, testy nezachytí.
- Firefox může fungovat, ale nikdo to neověřuje.
- Klávesové zkratky a popisky, které aplikace už mají, zůstávají.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
