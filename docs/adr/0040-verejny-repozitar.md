# ADR-0040: Repozitář je veřejný, kód proprietární a skutečná data do něj nepatří

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-09
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace drží majetek svého uživatele ([ADR-0002](0002-osobni-evidence-investic.md)). Repozitář
čtou AI agenti, CI a kdokoli na internetu.

## Rozhodnutí

- Repozitář je veřejný. Image je ve veřejném registru.
- Kód je proprietární: licence nedává právo ho spouštět, kopírovat, měnit ani šířit.
- Skutečné držení, částky, čísla účtů ani adresy peněženek nejsou nikde: v kódu, testech,
  dokumentaci, commitech, pull requestech, issue ani na snímcích. Příklady a testy jsou
  smyšlené.
- Tajemství repozitář nenese ([ADR-0023](0023-tajemstvi-a-klice-zdroju.md)).
- Logy nenesou obsah ([ADR-0033](0033-co-se-loguje.md)).

Pravidlo nese [github.md](../../.claude/rules/github.md) a
[vize](../product/vision.md), Soukromí.

## Zvažované alternativy

- Soukromý repozitář: pravidla ho tak popisovala od
  [#13](https://github.com/vdolek/EvilStock/pull/13) do
  [#23](https://github.com/vdolek/EvilStock/pull/23), 2026-12-08 až 2026-12-09. Platí veřejný:
  repozitář neobsahuje nic tajného a vlastník chce mít historii veřejně na GitHubu.
- Otevřená licence: repozitář nezapisuje.

## Důsledky

- Zákaz skutečných dat nehlídá žádný nástroj; drží ho pravidlo, agent a review.
- Chyba se nedá vzít zpět: co jednou bylo ve veřejném repozitáři nebo pull requestu, mohl
  někdo zkopírovat.
- Vzorek pro test se vyrábí smyšlený, ve tvaru, který zdroj posílá.
- Kód může číst kdokoli, tedy i ten, kdo hledá slabinu; bezpečnost nesmí stát na utajení kódu.

## Zdroje

- [docs/product/vision.md](../product/vision.md),
  [.claude/rules/github.md](../../.claude/rules/github.md),
  [docs/visual-proof.md](../visual-proof.md)
- [LICENSE.txt](../../LICENSE.txt), [README.md](../../README.md)
- PR [#13](https://github.com/vdolek/EvilStock/pull/13),
  [#23](https://github.com/vdolek/EvilStock/pull/23)
