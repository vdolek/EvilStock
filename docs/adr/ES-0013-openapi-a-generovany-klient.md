# ES-0013: Smlouvou API je dokument OpenAPI v repozitáři a klienta z něj generuje Orval

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** API a integrace
- **Důvod:** potvrzený vlastníkem

## Kontext

Backend je v .NET, frontend v TypeScriptu. Frontend volá API generovaným klientem
([SHR-0034](shared/SHR-0034-generovany-klient-api.md)); jak se generuje, si volí aplikace.

## Rozhodnutí

- Build generuje z kontrolerů a kontraktních DTO ([ES-0006](ES-0006-vrstvy-a-kontraktni-dto.md))
  dokument OpenAPI 3.1 `src/Api/openapi.json`. Dokument je v repozitáři a mění se v commitu, který
  mění API.
- Klienta z dokumentu generuje Orval před spuštěním, buildem, testy i lintem; v repozitáři není.
- Mimo generovaného klienta frontend `HttpClient` ani `httpResource` neimportuje.
- API jsou MVC kontrolery. Název akce je v celém API jedinečný a stává se `operationId`, podle
  kterého se jmenuje funkce klienta.
- Chyby vrací API jako ProblemDetails, chybu vstupu se stavem 400.

Podrobnosti nese [SDD-001](../sdd/sdd-001-architektura.md), Smlouva backend–frontend,
[api.md](../../.claude/rules/api.md) a [app.md](../../.claude/rules/app.md).

## Zvažované alternativy

SDD-001, sekce Rozhodnutí; důvod SDD neuvádí:

- Minimal API: platí MVC kontrolery.

## Důsledky

- Dokument v repozitáři ukazuje změnu API v diffu pull requestu.
- `dotnet r check-openapi` v CI selže, když dokument neodpovídá kódu.
- Generování dokumentu spouští `Program.cs` bez databáze; co při startu sahá na databázi, se při
  něm přeskakuje.
- Import `HttpClient` mimo klienta hlídá lint.

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [.claude/rules/api.md](../../.claude/rules/api.md),
  [.claude/rules/app.md](../../.claude/rules/app.md)
- [src/Api/openapi.json](../../src/Api/openapi.json),
  [orval.config.ts](../../src/App/EvilStock.App/orval.config.ts),
  [eslint.config.ts](../../src/App/EvilStock.App/eslint.config.ts)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1)
