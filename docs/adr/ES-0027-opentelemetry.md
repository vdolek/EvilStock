# ES-0027: Název služby v telemetrii je `evilstock` a instanci nese `host.name`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem

## Kontext

Logy a trasy jdou přes OTLP ([SHR-0012](shared/SHR-0012-telemetrie-otlp.md)). Aplikace běží i ve
více instancích ([ES-0007](ES-0007-stav-jen-v-postgresql.md)) a sama stahuje z cizích služeb
([ES-0008](ES-0008-prace-na-pozadi-se-zamkem-v-databazi.md)).

## Rozhodnutí

- Název služby je `evilstock`, instanci nese `host.name`.
- Trasy vznikají z ASP.NET Core, odchozích požadavků, dotazů do databáze a z vlastních spanů
  aplikace.

Příklad nastavení pro Seq a lokální Aspire Dashboard nese
[deploy/README.md](../../deploy/README.md), Telemetrie.

## Zvažované alternativy

Žádná zapsaná není.

## Důsledky

- Instance téže služby se v telemetrii rozliší podle `host.name`.

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [deploy/README.md](../../deploy/README.md),
  [.claude/rules/api.md](../../.claude/rules/api.md)
- [Program.cs](../../src/EvilStock.Host/Program.cs),
  [TraceSampler.cs](../../src/EvilStock.Host/TraceSampler.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#117](https://github.com/vdolek/EvilStock/pull/117),
  [#333](https://github.com/vdolek/EvilStock/pull/333)
