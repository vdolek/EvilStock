# ES-0031: Dokumentace má úrovně a každá věc stojí na jednom místě

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Repozitář nese SDD, ADR, pravidla pro agenty a README. Čtou je hlavně AI agenti, na
začátku každé práce znovu ([SHR-0005](shared/SHR-0005-instrukce-pro-ai.md)).

## Rozhodnutí

Každá úroveň má svou otázku a své místo:

| Úroveň | Otázka | Kdo mění |
| --- | --- | --- |
| [SDD](../sdd/README.md) | co aplikace dělá a jak se oblast chová; závazně | agent, v commitu kódu |
| [ADR](README.md) | proč a z čeho se vybíralo | agent, v pull requestu rozhodnutí |
| [Pravidla](../../.claude/rules/) a [CLAUDE.md](../../CLAUDE.md) | jak se pracuje s kódem | agent jen na žádost vlastníka |
| README a `docs/**` | postup a podrobnost potřebná občas | agent, v commitu kódu |

- Věc stojí na jednom místě; ostatní na ni odkazují.
- Co ukazuje kód, se nezapisuje.
- SDD říká produktové pravidlo nebo produktovou mez, nikdy jak ho kód provádí. Nenese historii
  ani zdůvodnění mimo místa, kde by text bez důvodu mátl.
- Dokumentace se mění ve stejném commitu jako kód, který ji mění.
- Kód, který se od SDD liší, upraví SDD ve stejném commitu; není to otázka na vlastníka.
- Podrobnost leží vedle toho, co popisuje: nasazení v `deploy/README.md`, spuštění ve skillu
  `run-app`.

Pravidla nese [instructions.md](../../.claude/rules/instructions.md),
[writing.md](../../.claude/rules/writing.md), [github.md](../../.claude/rules/github.md)
a [docs/sdd/README.md](../sdd/README.md).

## Zvažované alternativy

- Vize jako úroveň nad SDD: platila do [#345](https://github.com/vdolek/EvilStock/pull/345).
  Vlastník ji nechal smazat; důvod neuvedl. Co aplikace dělá, říkají SDD, rozsah produktu
  a jeho otevřené otázky [ES-0001](ES-0001-osobni-evidence-investic.md).
- SDD mění jen vlastník: platilo do [#137](https://github.com/vdolek/EvilStock/pull/137).
- Důvody přímo v SDD a pravidlech: neplatí; SDD i pravidla mají říkat, co platí, a důvod nese
  ADR ([SHR-0006](shared/SHR-0006-zaznamy-rozhodnuti.md)).
- Jen sekce Rozhodnutí v SDD: nese sporné body jedné oblasti bez data, zdrojů a důsledků a oblasti
  bez SDD nepokrývá.
- Jiné členění ani důvod zásady jednoho místa repozitář jinde nezapisuje. Důvod potvrdil
  vlastník: text na dvou místech se rozejde a text, který opisuje kód, zastará s jeho první
  změnou.

## Důsledky

- Agent ví, kam sáhnout: pro chování do SDD, pro důvod do ADR, pro postup do pravidel.
- Rozhodnutí se dotýká víc úrovní; změna, která mění chování i důvod, mění SDD i ADR.
- Oblasti bez SDD (CI, nasazení, práce s AI) popisují README, pravidla a ADR.
- SDD a kód drží v souladu agent a review; žádný nástroj to nehlídá.

## Zdroje

- [docs/sdd/README.md](../sdd/README.md), [sdd-000-template.md](../sdd/sdd-000-template.md)
- [CLAUDE.md](../../CLAUDE.md), [.claude/rules/instructions.md](../../.claude/rules/instructions.md),
  [.claude/rules/writing.md](../../.claude/rules/writing.md),
  [.claude/rules/github.md](../../.claude/rules/github.md)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#137](https://github.com/vdolek/EvilStock/pull/137),
  [#345](https://github.com/vdolek/EvilStock/pull/345)
