# ES-0033: Bezpečnostní funkce dávají ASP.NET Core Identity, Microsoft.IdentityModel a .NET

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** odvozený

## Kontext

Bezpečnostní funkce jsou z oficiálních knihoven ([SHR-0011](shared/SHR-0011-kod-a-testy.md)).
Přihlášení je vlastní kód ([ES-0034](ES-0034-vlastni-prihlaseni-heslem-a-odhlaseni.md)) a klíče zdrojů
šifruje aplikace ([ES-0022](ES-0022-tajemstvi-a-klice-zdroju.md)).

## Rozhodnutí

- Otisk hesla počítá ASP.NET Core Identity, tokeny vydává a ověřuje Microsoft.IdentityModel,
  šifruje a náhodná čísla dává .NET.
- Vlastní je postup přihlášení, ne funkce, na kterých stojí.

Pravidlo nese [code.md](../../.claude/rules/code.md).

## Zvažované alternativy

- Vlastní implementace: neplatí. Odvozeno: chybu ve vlastní kryptografii testy ani review spolehlivě
  neodhalí.

## Důsledky

- Oprava zranitelnosti v knihovně přichází aktualizací balíčku nebo .NET
  ([SHR-0007](shared/SHR-0007-ci-a-zavislosti.md)).

## Zdroje

- [.claude/rules/code.md](../../.claude/rules/code.md)
- [AuthService.cs](../../src/Business/EvilStock.Business/Auth/AuthService.cs),
  [SourceKeyCipher.cs](../../src/Business/EvilStock.Business/SourceKeys/SourceKeyCipher.cs)
- PR [#349](https://github.com/vdolek/EvilStock/pull/349)
