# SHR-0036: Knihovna, nástroj i image třetí strany je udržovaný a široce používaný

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

Pravidlo o udržovaných a široce používaných závislostech platilo jen tam, kde šlo o to, co smí AI
přidat sama. Nástrojů a image se netýkalo a neplatilo ve všech repozitářích.

## Rozhodnutí

- Knihovna, nástroj i image třetí strany je udržovaný a široce používaný. Platí to pro backend,
  frontend i všechno ostatní.
- Přidá se, jen když je potřeba. Malá neznámá knihovna se zbytečně nepoužije.
- O výjimce rozhoduje vlastník předem. Důvod se zapíše do ADR, u volby uvnitř jednoho stacku do
  jeho README.

## Zvažované alternativy

- Pravidlo jen pro to, co smí AI přidat bez ptaní: platilo dřív. Netýkalo se nástrojů ani image.

## Důsledky

- Meze pro „udržovaný“ a „široce používaný“ určené nejsou. Posuzuje je autor změny a vlastník.
- Už zavedené závislosti a image se tímto rozhodnutím nemění a zpětně prověřené nejsou.
- [Zranitelnosti](SHR-0013-zranitelnosti-a-klice.md) se hlídají i u vybraných závislostí.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
