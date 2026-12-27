# ADR-0001: Významná rozhodnutí se zapisují jako ADR

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Rozhodnutí stála v sekcích Rozhodnutí jednotlivých SDD, v pravidlech, v popisech pull requestů
a v komentářích kódu. Pravidla ani SDD neříkají proč a nenesou historii
([writing.md](../../.claude/rules/writing.md), [šablona SDD](../sdd/sdd-000-template.md)), takže
důvod a zvažované alternativy šly dohledat jen z pull requestů, nebo vůbec. CI, nasazení a práce
s AI žádné SDD nemají.

## Rozhodnutí

- Významné rozhodnutí má ADR v `docs/adr/` podle [šablony](0000-sablona.md);
  [README](README.md) nese konvence a rejstřík.
- Sada popisuje stav platný k 2026-12-26. Rozhodnutí, která do té doby zanikla, vlastní ADR
  nemají; stojí jen v sekci Zvažované alternativy toho, co je nahradilo.
- Nové nebo změněné významné rozhodnutí přináší ADR v pull requestu, který ho zavádí
  ([workflow.md](../../.claude/rules/workflow.md)).
- ADR na SDD, pravidla a README odkazuje a jejich text neopakuje.

## Zvažované alternativy

- Jen sekce Rozhodnutí v SDD: nese sporné body návrhu jedné oblasti bez data, zdrojů a důsledků
  a oblasti bez SDD nepokrývá.
- Jiná alternativa zapsaná není.

## Důsledky

- Důvod rozhodnutí a jeho zdroje jsou na jednom místě.
- Pull request s významným rozhodnutím má o soubor víc.
- ADR a SDD se překrývají v tom, co platí; změna rozhodnutí mění oba.
- `Důvod: odvozený` značí zdůvodnění, které nikdo nepotvrdil.

## Zdroje

- [.claude/rules/workflow.md](../../.claude/rules/workflow.md), [README](README.md), [0000-sablona.md](0000-sablona.md)
- [docs/sdd/README.md](../sdd/README.md), [.claude/rules/writing.md](../../.claude/rules/writing.md)
- PR [#342](https://github.com/vdolek/EvilStock/pull/342)
