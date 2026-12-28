# SHR-0026: Nečekaná chyba otevře okno s popisem a podrobnostmi ke zkopírování

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Nečekanou chybu ukazovala jen někde vlastní stránka. Jinde uživatel nedostal žádné hlášení, nebo se
chyba jen zapsala do konzole prohlížeče.

## Rozhodnutí

- Okno otevře výjimka, kterou v prohlížeči nikdo nezachytil, odmítnutý příslib bez obsluhy
  a v aplikaci s API odpověď API 5xx.
- Výpadek připojení, vypršený časový limit, přerušený požadavek, nenačtený modul a odmítnutý vstup
  okno neotevřou, ani odpověď 5xx, kterou API posílá záměrně, když neodpoví cizí zdroj dat.
  Zůstávají hláškou na stránce.
- Okno neradí, co dál. Říká to jeho tlačítko: „Zavřít“ okno jen zavře, „Načíst stránku znovu“ načte
  stránku.
- Okno má ve všech aplikacích stejný obsah a texty, vzhled má podle aplikace: nadpis „Něco se
  pokazilo“, popis, rozbalovací „Podrobnosti“, „Kopírovat“, „Zavřít“ a „Načíst stránku znovu“.
- Podrobnosti nesou chybu, stránku, čas, verzi a prohlížeč, u chyby v prohlížeči i výpis volání,
  u chyby API ID trasy, metodu a cestu požadavku. Nenesou obsah požadavku ani odpovědi.
- Parametry adres nenese stránka, požadavek, text chyby ani výpis volání.
- ID trasy je z `traceId` v Problem Details. Podle něj se požadavek najde v Seq.
- Dokud je okno otevřené, další chyba ho nezmění.
- Chyby z prohlížeče se na server neposílají.

## Zvažované alternativy

- Vlastní stránka chyby: platila dřív. Zahodí, co uživatel na stránce rozepsal.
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

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
