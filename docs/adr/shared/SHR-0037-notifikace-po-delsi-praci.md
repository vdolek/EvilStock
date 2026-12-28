# SHR-0037: Po delší práci pošle agent vlastníkovi jednu notifikaci na telefon

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

Vlastník chce po delší práci AI dostat zprávu na telefon. Důvod neuvedl.

## Rozhodnutí

- Po dokončení delší práce pošle agent vlastníkovi jednu push notifikaci na telefon za každý
  výsledek.

## Zvažované alternativy

- Jiné alternativy zapsané nejsou.

## Důsledky

- Co je delší práce, určené není. Posuzuje to agent.
- Notifikaci jde poslat jen tam, kde má agent nástroj, který ji pošle.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
