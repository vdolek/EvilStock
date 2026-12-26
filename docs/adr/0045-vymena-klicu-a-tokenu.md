# ADR-0045: Klíče a tokeny se mění jen při podezření na únik nebo při vypršení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** odvozený

## Kontext

Nasazení drží vlastní tajemství a uživatel klíče zdrojů
([ADR-0023](0023-tajemstvi-a-klice-zdroju.md)). Workflow nasazení potřebuje token
([ADR-0031](0031-automaticke-nasazeni.md)).

## Rozhodnutí

- Klíč nebo token se mění při podezření na únik nebo když vyprší.
- Pravidelný plán výměny není.

Postup výměny každého z nich nese [deploy/README.md](../../deploy/README.md), Výměna klíčů a tokenů.

## Zvažované alternativy

- Výměna v pravidelných intervalech: neplatí. Důvod vlastník neuvedl. Odvozeno: nasazení má jednoho
  správce a výměna šifrovacího klíče znamená zadat klíče zdrojů znovu.

## Důsledky

- Únik, o kterém nikdo neví, výměna neukončí.
- Prošlý token zastaví nasazení, dokud se nevymění ([ADR-0031](0031-automaticke-nasazeni.md)).

## Zdroje

- [deploy/README.md](../../deploy/README.md)
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
