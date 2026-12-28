# ADR-0061: Popis pull requestu končí tabulkou snímků před změnou a po ní

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Snímky stály v anglické části popisu, pod sebou a v plné šířce, takže oddělovaly anglický text od
českého. Ukazovaly jen stav po změně.

## Rozhodnutí

- Popis pull requestu je nejdřív anglicky, pak česky a na konci jsou snímky.
- Snímky jsou tabulka zmenšenin, které vedou na plnou velikost: vlevo stav před, vpravo po,
  u každé obrazovky řádek pro desktop a pod ním pro mobil.
- Kde jedna strana není, třeba u nové obrazovky, je pomlčka.
- Tabulku vypíše skript, který snímky nahrává. Ručně se neskládá.

Postup nese [docs/visual-proof.md](../visual-proof.md).

## Zvažované alternativy

- Snímky v anglické části pod sebou: platilo do 2026-12-28. K českému textu se muselo rolovat přes
  ně.

## Důsledky

- Autor pořizuje snímky dvakrát, z výchozí větve a ze své.

## Zdroje

- [docs/visual-proof.md](../visual-proof.md),
  [push-pr-images.sh](../../.github/scripts/push-pr-images.sh),
  [pull_request_template.md](../../.github/pull_request_template.md)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
