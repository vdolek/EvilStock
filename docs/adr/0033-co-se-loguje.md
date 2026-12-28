# ADR-0033: Log nese jen identifikátory: žádné částky, čísla účtů, adresy peněženek ani přihlašovací údaje

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-15
- **Oblast:** Telemetrie
- **Důvod:** doložený

## Kontext

Co se loguje, určuje [SHR-0017](shared/SHR-0017-co-se-loguje.md). Aplikace drží majetek uživatele,
proto je třeba říct, co v ní je identifikátor a co obsah.

## Rozhodnutí

- Obsahem jsou částky, čísla účtů, adresy peněženek a přihlašovací údaje. Symbol a ISIN jsou
  veřejné kódy, tedy identifikátory.
- Span odchozího požadavku na zdroj peněženky nese jen známá slova cesty; adresa a klíč jsou
  zamaskované.
- Výsledky, které se logují: počty importu a stažení, přihlášení s uživatelem, zamčení, opakovaně
  použitý token, odmítnutý import, přeskočený běh a změna při startu.
- Stejný záznam jako požadavek na `/api/**` má i odpověď 5xx mimo `/api/**`.
- Výjimka se loguje celá, se zprávou i zásobníkem. Kde by mohla citovat obsah (odmítnutý import,
  nastavení nebo klíč, který nejde přečíst), nese log jen identifikátor.

Pravidla nese [logging.md](../../.claude/rules/logging.md) a
[api.md](../../.claude/rules/api.md), Secrets and logging.

## Zvažované alternativy

- Posílat identifikátor trasy ven: neplatí; zdroje jednoho běhu by si podle něj spojily adresy
  uživatele ([#265](https://github.com/vdolek/EvilStock/pull/265), komentář v `Program.cs`).

## Důsledky

- Nové slovo v cestě klienta peněženky se musí přidat i do maskování, jinak se ukáže jako
  výpustka ([#239](https://github.com/vdolek/EvilStock/pull/239), Risks).
- Trasa končí na hranici aplikace; s logy cizí služby ji spojit nejde.

## Zdroje

- [.claude/rules/logging.md](../../.claude/rules/logging.md),
  [.claude/rules/api.md](../../.claude/rules/api.md), [deploy/README.md](../../deploy/README.md)
- [RequestLoggingMiddleware.cs](../../src/EvilStock.Host/RequestLoggingMiddleware.cs),
  [OutgoingRequestSpans.cs](../../src/EvilStock.Host/OutgoingRequestSpans.cs),
  [Spans.cs](../../src/Business/EvilStock.Business/Tracing/Spans.cs)
- PR [#117](https://github.com/vdolek/EvilStock/pull/117),
  [#237](https://github.com/vdolek/EvilStock/pull/237),
  [#239](https://github.com/vdolek/EvilStock/pull/239),
  [#265](https://github.com/vdolek/EvilStock/pull/265)
