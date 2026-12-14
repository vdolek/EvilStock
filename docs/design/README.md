# Vizuální předloha

Statické HTML předlohy, ze kterých se implementuje vzhled podle
[SDD-002](../sdd/sdd-002-vzhled.md). Soubor bez přípony je v šířce 1440 px, předloha s příponou
`-mobil` v šířce 390 px. Soubory jsou závazné na hodnoty: barvu, rozestup, rádius, velikost písma
a ikonu čti odsud. Stavy, které předloha neukazuje, řídí SDD-002 a SDD dané agendy.

Předlohy jsou statické a data v nich jsou smyšlená. Otevři je v prohlížeči přímo ze souboru.

| Soubor | Obsah |
| --- | --- |
| [`komponenty.html`](komponenty.html) | Horní lišta, tlačítka, pole, karty, souhrnné dlaždice, tabulka, hlášky, prázdný stav, barvy, písma a ikony |
| [`rozvrzeni-mobil.html`](rozvrzeni-mobil.html) | Lišta, nadpis stránky, karta a seznam na mobilu |
| [`prihlaseni.html`](prihlaseni.html) | Přihlašovací stránka |
| [`prihlaseni-mobil.html`](prihlaseni-mobil.html) | Přihlašovací stránka na mobilu s chybou přihlášení |
| [`zmena-hesla.html`](zmena-hesla.html) | Nastavení se změnou hesla, lišta s uživatelem a odhlášením |
| [`zmena-hesla-mobil.html`](zmena-hesla-mobil.html) | Změna hesla na mobilu s chybou současného hesla a spodní navigací |
| [`spodni-menu-mobil.html`](spodni-menu-mobil.html) | Spodní navigace na mobilu |
| [`prehled.html`](prehled.html) | Přehled: výběr portfolií, období, varování, dlaždice, graf a tabulka portfolií |
| [`prehled-mobil.html`](prehled-mobil.html) | Přehled na mobilu |
| [`vyber-mobil.html`](vyber-mobil.html) | Výběr portfolií na mobilu ve spodním panelu |
| [`prehled-stitky.html`](prehled-stitky.html) | Přehled s výběrem podle štítků a tabulkou štítků |
| [`prehled-stitky-mobil.html`](prehled-stitky-mobil.html) | Přehled podle štítků na mobilu s volbou řazení |
| [`vyber-stitky-mobil.html`](vyber-stitky-mobil.html) | Výběr podle štítků na mobilu ve spodním panelu |
| [`stitky.html`](stitky.html) | Nastavení: štítky, jejich portfolia, přejmenování a smazání |
| [`stitky-mobil.html`](stitky-mobil.html) | Štítky v Nastavení na mobilu |
| [`data.html`](data.html) | Data: nahrání exportu Portu s výsledkem a chybou, ceny a kurzy, poslední běhy |
| [`data-mobil.html`](data-mobil.html) | Data na mobilu |

Zdrojem předloh je návrhové plátno v Claude; tyhle soubory jsou jeho vyexportovaná podoba.
Změna vzhledu vymění předlohu celou a upraví SDD-002 ve stejném pull requestu. Obsah stránek
upřesňuje SDD dané agendy, přihlášení [SDD-003](../sdd/sdd-003-prihlaseni.md).
