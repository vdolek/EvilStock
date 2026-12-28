# SHR-0038: Podporují se poslední verze Chrome, Edge a Safari a základ přístupnosti

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Nahrazeno SHR-0016
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `web-ui`

## Kontext

Aplikace používá vlastník, na počítači i na telefonu. Podporované prohlížeče zapsané nebyly.

## Rozhodnutí

- Podporují se poslední verze Chrome, Edge a Safari, i na iPhonu.
- Testy v prohlížeči běží jen v Chromiu.
- Aplikace jde ovládat klávesnicí, prvky mají popisky a text má čitelný kontrast.
- Shoda s normou přístupnosti se neověřuje a výkon se v CI neměří.

## Zvažované alternativy

- Přístupnost neřešit vůbec: ovládání klávesnicí používá i vlastník.

## Důsledky

- Chybu, která nastane jen v Safari, testy nezachytí.
- Firefox může fungovat, ale nikdo to neověřuje.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
