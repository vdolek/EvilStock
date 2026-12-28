# SHR-0025: Popis pull requestu končí tabulkou snímků před změnou a po ní

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `web-ui`

## Kontext

Vzhled nehlídají testy a návrh není v repozitáři. Snímky stály v anglické části popisu, pod sebou
a v plné šířce, takže oddělovaly anglický text od českého, a ukazovaly jen stav po změně.

## Rozhodnutí

- Pull request, který mění obrazovku, nese snímky každé změněné obrazovky v desktopové i mobilní
  velikosti, se smyšlenými daty.
- Popis pull requestu je nejdřív anglicky, pak česky a na konci jsou snímky.
- Snímky jsou tabulka zmenšenin, které vedou na plnou velikost: vlevo stav před, vpravo po,
  u každé obrazovky řádek pro desktop a pod ním pro mobil.
- Kde jedna strana není, třeba u nové obrazovky, je pomlčka.
- Snímky pořizuje skript, který selže, když stránka vyhodí chybu.
- Obrázky nejsou v diffu. Leží na osiřelé větvi `docs/images` a popis na ně odkazuje přes větev, ne
  přes commit.
- Tabulku vypíše skript, který snímky nahrává. Ručně se neskládá.

## Zvažované alternativy

- Snímky v anglické části pod sebou: platilo dřív. K českému textu se muselo rolovat přes ně.
- Adresa obrázku na konkrétní commit: platila dřív.

## Důsledky

- Autor pořizuje snímky dvakrát, z výchozí větve a ze své.
- Větev `docs/images` jen roste; ruleset ji chrání před smazáním a přepsáním.
- Nový push souboru téhož jména vymění obrázek i v popisu.

## Zdroje

- [SHR-0001](SHR-0001-jazyk-a-styl-textu.md), [SHR-0002](SHR-0002-pull-requesty-review-a-slucovani.md)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
