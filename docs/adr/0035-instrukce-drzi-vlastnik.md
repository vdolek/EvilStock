# ADR-0035: Instrukce mění jen vlastník a nejasnost je otázka na něj

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Instrukce určují, co agent smí a jak pracuje ([ADR-0034](0034-instrukce-pro-ai.md)). Tentýž
agent má nástroje, kterými je může přepsat.

## Rozhodnutí

- `CLAUDE.md` a `.claude/**` mění agent jen na výslovnou žádost vlastníka.
- Úprava má postup, který říká hook: založit soubor `.claude/allow-meta-edits`, upravit, soubor smazat. Soubor
  je v `.gitignore`.
- Hook před každým zápisem do těchto cest ověří, že soubor existuje, a jinak zápis odmítne
  s návodem.
- Kód, který odporuje instrukci, je otázka na vlastníka, nikdy úprava instrukce.
- Co je nejasné, je otázka na vlastníka, položená dřív, než práce, které se týká, pokračuje.
- SDD mění agent sám, ve stejném commitu jako kód ([ADR-0038](0038-urovne-dokumentace.md)).
- Vlastník rozhoduje předem o destruktivní migraci, změně přihlášení a bezpečnostních hlaviček,
  přepsání něčeho, co funguje, a závislosti, která není aktivně spravovaná a široce používaná.
- Slučuje a konverzace v review uzavírá jen vlastník
  ([ADR-0036](0036-vetev-pull-request-a-review.md)).

Pravidla nese [instructions.md](../../.claude/rules/instructions.md),
[code.md](../../.claude/rules/code.md) a [github.md](../../.claude/rules/github.md).

## Zvažované alternativy

- Vize mezi soubory, které mění jen vlastník: do
  [#345](https://github.com/vdolek/EvilStock/pull/345), který vizi smazal
  ([ADR-0038](0038-urovne-dokumentace.md)).
- SDD jen na žádost vlastníka: platilo do
  [#137](https://github.com/vdolek/EvilStock/pull/137). Od něj kód, který se od SDD liší, SDD
  ve stejném commitu upraví, místo aby byl otázkou na vlastníka.
- Agent upravuje instrukce volně, nebo je hlídá jen review: repozitář jinde nezapisuje. Důvod
  potvrdil vlastník: agent by si pravidlo mohl přizpůsobit kódu, který právě napsal; hook úpravu
  zastaví dřív, než vznikne, a nespoléhá na to, že si jí vlastník v diffu všimne.

## Důsledky

- Pravidla se nemění mimochodem; každá změna má za sebou žádost vlastníka.
- Hook je pojistka proti omylu, ne zábrana: soubor zakládá agent sám a při nečitelném vstupu
  hook zápis propustí.
- Hook hlídá nástroje pro úpravu souborů; zápis příkazem shellu nevidí.
- Otázka práci zastaví, dokud vlastník neodpoví; práce, které se netýká, běží dál.
- Rozpor kódu s SDD se řeší úpravou SDD, rozpor s pravidlem otázkou. Hranice mezi nimi je na
  úsudku agenta.

## Zdroje

- [.claude/rules/instructions.md](../../.claude/rules/instructions.md),
  [.claude/rules/code.md](../../.claude/rules/code.md),
  [.claude/rules/github.md](../../.claude/rules/github.md)
- [Deny-MetaEdit.ps1](../../.claude/hooks/Deny-MetaEdit.ps1),
  [settings.json](../../.claude/settings.json)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#13](https://github.com/vdolek/EvilStock/pull/13),
  [#137](https://github.com/vdolek/EvilStock/pull/137),
  [#345](https://github.com/vdolek/EvilStock/pull/345)
