# SHR-0039: Obecnou změnu podřízený projekt navrhne EvilBrains a sám ji nezavádí

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Práce s AI
- **Důvod:** odvozený
- **Platí pro:** `all`

## Kontext

Obecná změna se často objeví při práci v jednom podřízeném projektu. Zavedená jen tam by projekty
rozešla. Aby ji projekt mohl předat, musí jeho repozitář říct komu.

## Rozhodnutí

- EvilBrains je nadřazený projekt, který drží společný základ podřízených projektů.
- Když podřízený projekt narazí na změnu, která není jen jeho, nezavede ji a pošle návrh zprávou
  Claude projektu EvilBrains. Jde o pravidla pro AI, workflow, šablony, konvence a společná
  rozhodnutí.
- EvilBrains návrh probere s vlastníkem a schválenou změnu zavede všude, kde má platit.
- Opravu vlastního kódu dělá podřízený projekt sám.
- Repozitář podřízeného projektu smí jmenovat EvilBrains, jen jako nadřazený projekt. O jeho obsahu a
  ostatních podřízených projektech nepíše.

## Zvažované alternativy

- Pravidlo jen v paměti projektů, bez zmínky v repozitářích: platilo krátce předtím, vlastník ho
  chce v repozitářích.

## Důsledky

- Obecná změna čeká na rozhodnutí a převzetí z EvilBrains.
- Co je obecné, posuzuje agent.
- Jméno EvilBrains je ve veřejných repozitářích vidět.

## Zdroje

- `.claude/rules/shared-changes.md`
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
