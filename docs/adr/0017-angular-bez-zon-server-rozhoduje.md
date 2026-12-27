# ADR-0017: Frontend je Angular bez zón se signály a rozhoduje server

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Frontend je jednostránková aplikace, kterou podává týž proces jako API
([ADR-0006](0006-jeden-proces-a-jeden-origin.md)). Výpočty stavu, výnosů a daní potřebují
přesná čísla a jedno místo pravdy ([ADR-0010](0010-stav-se-pocita-pri-dotazu.md)).

## Rozhodnutí

- Frontend je Angular: samostatné komponenty, bez zón, přísný TypeScript i šablony.
- Stav žije v signálech. Formuláře jsou Signal Forms.
- Stránka žije ve vlastní složce a načítá se líně.
- Frontend renderuje a sbírá vstup; rozhoduje server. Co server spočítá, frontend nepřepočítává.
- Čísla zaokrouhluje jen frontend, při zobrazení; API vrací přesné hodnoty.
- Výběr a období stránky jsou v adrese, takže je přežije obnovení i sdílení odkazu.
- `any`, `@ts-ignore`, `NgZone` ani vypnutí lintu v souboru se nepoužívají.

Pravidla nese [app.md](../../.claude/rules/app.md),
[frontend.md](../../.claude/rules/frontend.md) a
[SDD-001](../sdd/sdd-001-architektura.md), Vrstvy; zaokrouhlení a adresu
[SDD-007](../sdd/sdd-007-prehled-a-import.md).

## Zvažované alternativy

- Jiný framework, zóny nebo reaktivní formuláře: repozitář je nezapisuje; Angular a jeho režim
  určil vlastník v zadání aplikace.
- Pamatovat výběr v zařízení nebo nikde (SDD-007, Rozhodnutí): platí adresa; odkaz jde
  zkopírovat.

## Důsledky

- Starší vzory Angularu (`NgModule`, `zone.js`, reaktivní formuláře) v kódu nejsou; příklad
  psaný pro ně jde převzít jen po úpravě.
- Pravidla hlídá lint: zakázané importy a zákaz konfigurace lintu v souboru.
- Dvě zobrazení téhož čísla se neliší, protože ho počítá jen server.
- Každá stránka je vlastní balíček a stahuje se, až když se otevře.

## Zdroje

- [.claude/rules/app.md](../../.claude/rules/app.md),
  [SDD-001](../sdd/sdd-001-architektura.md), [SDD-007](../sdd/sdd-007-prehled-a-import.md)
- [eslint.config.ts](../../src/App/EvilStock.App/eslint.config.ts),
  [package.json](../../src/App/EvilStock.App/package.json)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#96](https://github.com/vdolek/EvilStock/pull/96),
  [#158](https://github.com/vdolek/EvilStock/pull/158),
  [#185](https://github.com/vdolek/EvilStock/pull/185)
