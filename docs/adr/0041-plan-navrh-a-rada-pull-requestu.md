# ADR-0041: Větší změna má předem schválený plán a návrh a jde řadou navazujících pull requestů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** odvozený

## Kontext

Změny píší AI agenti; vlastník zadává, rozhoduje a schvaluje
([ADR-0036](0036-vetev-pull-request-a-review.md)). Pravidla říkala, jak má vypadat pull
request, ne jak větší změna vzniká. Řady navazujících pull requestů přitom vznikaly (například
[#29](https://github.com/vdolek/EvilStock/pull/29),
[#30](https://github.com/vdolek/EvilStock/pull/30) a
[#31](https://github.com/vdolek/EvilStock/pull/31)) a návrhy obrazovek se kreslily mimo
repozitář ([ADR-0037](0037-overeni-v-bezici-aplikaci.md)).

## Rozhodnutí

- Funkce nebo větší změna má nejdřív plán. Plán jde vlastníkovi se všemi otázkami najednou
  a implementace začíná po jeho souhlasu.
- Plán a implementaci dělají různé modely.
- Nová nebo změněná obrazovka se nejdřív nakreslí mimo repozitář, v desktopové i mobilní
  velikosti, a staví se, až vlastník návrh
  schválí.
- Práce nad jedno téma, nebo větší, než jde naráz zkontrolovat, končí vždy řadou pull requestů:
  každý míří na větev předchozího a vlastník je dostane společně v pořadí slučování. Oprava patří
  do větve pull requestu, kterého se týká; jak, určuje
  [ADR-0043](0043-opravy-v-puvodnich-commitech.md).
- Security review ([ADR-0036](0036-vetev-pull-request-a-review.md)) běží nad celou řadou
  jednou, když je řada hotová.

Pravidla nese [workflow.md](../../.claude/rules/workflow.md),
[screens.md](../../.claude/rules/screens.md) a [github.md](../../.claude/rules/github.md).

## Zvažované alternativy

Vlastník postup potvrdil a určil, že patří do pravidel; důvod neuvedl a repozitář ho nenese.
Odvozeno:

- Implementace bez schváleného plánu: o tvaru změny by vlastník rozhodoval až nad hotovým
  kódem a změna směru by znamenala kód přepsat.
- Plán i implementace jedním modelem: návrh změny a psaní kódu podle hotového plánu mají různé
  nároky a každou část dělá model, který se na ni hodí.
- Návrh obrazovky až v kódu: změnit návrh je levnější než změnit hotovou obrazovku.
- Jeden velký pull request: řada drží každý pull request u jednoho tématu a vlastník ji čte
  a slučuje po částech.

## Důsledky

- Větší změna začíná později: čeká na souhlas vlastníka s plánem a s návrhem.
- Plán ani návrh obrazovky repozitář nenese; nese až výsledek: kód, SDD a ADR.
- Řada se slučuje odspodu.
- Které modely plán a implementaci dělají, pravidlo neurčuje.
- Kdy je změna větší, je na úsudku agenta; malá změna jde rovnou pull requestem.

## Zdroje

- [.claude/rules/workflow.md](../../.claude/rules/workflow.md),
  [.claude/rules/github.md](../../.claude/rules/github.md)
- Řada i pro změnu příliš velkou na jednu kontrolu: rozhodnutí vlastníka z 2026-12-27, mimo
  repozitář
- PR [#29](https://github.com/vdolek/EvilStock/pull/29),
  [#30](https://github.com/vdolek/EvilStock/pull/30),
  [#31](https://github.com/vdolek/EvilStock/pull/31),
  [#148](https://github.com/vdolek/EvilStock/pull/148),
  [#342](https://github.com/vdolek/EvilStock/pull/342)
