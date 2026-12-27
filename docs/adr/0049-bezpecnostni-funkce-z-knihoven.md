# ADR-0049: Bezpečnostní funkce jsou jen z oficiálních knihoven

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** odvozený

## Kontext

Přihlášení je vlastní kód ([ADR-0051](0051-vlastni-prihlaseni-heslem-a-odhlaseni.md)) a klíče zdrojů
šifruje aplikace ([ADR-0023](0023-tajemstvi-a-klice-zdroju.md)). Obojí stojí na kryptografii.

## Rozhodnutí

- Kryptografie, ověření podpisu a čtení vstupu, na kterém závisí bezpečnostní rozhodnutí, jsou
  z oficiálních a běžně používaných knihoven, nikdy vlastní.
- Otisk hesla počítá ASP.NET Core Identity, tokeny vydává a ověřuje Microsoft.IdentityModel,
  šifruje a náhodná čísla dává .NET.

Pravidlo nese [code.md](../../.claude/rules/code.md).

## Zvažované alternativy

- Vlastní implementace: neplatí. Důvod pravidlo neuvádí. Odvozeno: chybu ve vlastní
  kryptografii testy ani review spolehlivě neodhalí.

## Důsledky

- Vlastní zůstává postup přihlášení, ne funkce, na kterých stojí.
- Oprava zranitelnosti v knihovně přichází aktualizací balíčku nebo .NET
  ([ADR-0027](0027-pripnute-verze-a-dependabot.md)).

## Zdroje

- [.claude/rules/code.md](../../.claude/rules/code.md)
- [AuthService.cs](../../src/Business/EvilStock.Business/Auth/AuthService.cs),
  [SourceKeyCipher.cs](../../src/Business/EvilStock.Business/SourceKeys/SourceKeyCipher.cs)
- PR [#349](https://github.com/vdolek/EvilStock/pull/349)
