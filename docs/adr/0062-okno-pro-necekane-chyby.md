# ADR-0062: Nečekaná chyba otevře okno s popisem a podrobnostmi ke zkopírování

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Nečekaná chyba se jen zapsala do konzole prohlížeče.

## Rozhodnutí

- Okno otevře výjimka, kterou v prohlížeči nikdo nezachytil, odmítnutý příslib bez obsluhy a odpověď
  API 5xx.
- Výpadek připojení a odmítnutý vstup okno neotevřou, ani odpověď 5xx, kterou API posílá záměrně, když
  neodpoví cizí zdroj dat. Zůstávají hláškou na stránce.
- Okno neradí, co dál. Říká to jeho tlačítko: „Zavřít“ okno jen zavře, „Načíst stránku znovu“ načte
  stránku.
- Okno má nadpis „Něco se
  pokazilo“, popis, rozbalovací „Podrobnosti“, „Kopírovat“, „Zavřít“ a „Načíst stránku znovu“.
- Podrobnosti nesou chybu, ID trasy, metodu a cestu požadavku, stránku, čas, verzi a prohlížeč,
  u chyby v prohlížeči i výpis volání. Nenesou parametry adresy ani obsah požadavku a odpovědi.
- ID trasy je z `traceId` v Problem Details. Podle něj se požadavek najde v Seq.
- Dokud je okno otevřené, další chyba ho nezmění.
- Chyby z prohlížeče se na server neposílají.

## Zvažované alternativy

- Vlastní stránka chyby: zahodí, co uživatel na stránce rozepsal.
- Věta s radou, co udělat: slibovala, že rozepsané údaje zůstanou, což po chybě zaručit nejde,
  a u zápisu s neznámým výsledkem by vedla k jeho zopakování.
- Otevírat okno i při výpadku připojení: na mobilu je běžný a stránky pro něj hlášku mají.
- Posílat chyby z prohlížeče do logu: vlastník to zatím nechce. Chyba je jen v okně, odkud jde
  zkopírovat.

## Důsledky

- Stránka při 5xx dál ukáže vlastní hlášku; okno k ní přidá podrobnosti.
- Odpověď 5xx z proxy ID trasy nemá, řádek pak chybí.
- Text výjimky v prohlížeči může obsahovat hodnotu, se kterou kód pracoval; uživatel ho před odesláním
  vidí.

## Zdroje

- [frontend.md](../../.claude/rules/frontend.md)
- [errors](../../src/App/EvilStock.App/src/app/errors)
- Schválený návrh vzhledu a rozhodnutí vlastníka z 2026-12-27, mimo repozitář
