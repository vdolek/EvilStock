# Vizuální předloha

Statické HTML předlohy, ze kterých se implementuje vzhled podle
[SDD-002](../sdd/sdd-002-vzhled.md). Soubor bez přípony je v šířce 1440 px, předloha s `-mobil` v
názvu v šířce 390 px a `modaly.html` v šířce 2240 px.
Soubory jsou závazné na stavbu stránky a na hodnoty: barvu, rozestup, rádius, velikost písma a
ikonu čti odsud. Stavy, které předloha neukazuje, řídí SDD-002 a SDD dané agendy.

Předlohy jsou statické a data v nich jsou smyšlená. Otevři je v prohlížeči přímo ze souboru.

| Soubor | Obsah |
| --- | --- |
| [`komponenty.html`](komponenty.html) | Tlačítka, stavy, hlášky, načítání a ukládání, výběr a stránkování, nápověda, soukromý režim a ikony s jejich významem |
| [`modaly.html`](modaly.html) | Modaly: smazání importu, zápisu a klíče, nový účet, výsledek importu, odmítnutý soubor, výměna, štítek, nový zápis akcií, klíč API, adresa peněženky |
| [`prehled.html`](prehled.html) | Přehled: hlavička s obdobím a tlačítky, panel Výběr vedle grafu, graf, dlaždice a tabulka štítků |
| [`prehled-portfolia.html`](prehled-portfolia.html) | Přehled v režimu Portfolia: strom v panelu Výběr a tabulka portfolií |
| [`prehled-vyber.html`](prehled-vyber.html) | Panel Výběr se zaškrtnutým štítkem: Zrušit filtr nad blokem Ve výběru |
| [`prehled-vyber-hledani.html`](prehled-vyber-hledani.html) | Hledání v panelu Výběr se zvýrazněním |
| [`prehled-soukromy.html`](prehled-soukromy.html) | Přehled v soukromém režimu |
| [`prehled-nacitani.html`](prehled-nacitani.html) | Přehled při načítání po změně výběru |
| [`prehled-zoom-tazeni.html`](prehled-zoom-tazeni.html) | Graf při výběru úseku tažením |
| [`prehled-zoom-vysledek.html`](prehled-zoom-vysledek.html) | Přehled po přiblížení grafu: období Vlastní s polem Od–Do a tlačítko Zpět u rozsahu dní |
| [`prehled-kalendar.html`](prehled-kalendar.html) | Období Vlastní s otevřeným kalendářem |
| [`prehled-napoveda.html`](prehled-napoveda.html) | Dlaždice výnosu s otevřenou nápovědou |
| [`graf-hodnota.html`](graf-hodnota.html) | Graf v pohledu Hodnota s pruhem značek výběrů a otevřenou značkou |
| [`graf-pricist.html`](graf-pricist.html) | Graf Hodnota se zapnutým Přičíst výběry |
| [`graf-shluk.html`](graf-shluk.html) | Shluk značek výběrů s počtem a jeho popiskem |
| [`graf-zisk.html`](graf-zisk.html) | Graf v pohledu Zisk od nuly na začátku období |
| [`graf-vynos.html`](graf-vynos.html) | Graf v pohledu Výnos |
| [`graf-vklady.html`](graf-vklady.html) | Graf v pohledu Vklady: sloupce po měsících, průměr a popisek měsíce |
| [`graf-vklady-filtr.html`](graf-vklady-filtr.html) | Vklady za vlastní období s částečnými měsíci a převodem z portfolia mimo výběr |
| [`graf-mobil-hodnota.html`](graf-mobil-hodnota.html) | Graf Hodnota na mobilu |
| [`graf-mobil-vynos.html`](graf-mobil-vynos.html) | Graf Výnos na mobilu |
| [`graf-mobil-vklady.html`](graf-mobil-vklady.html) | Graf Vklady na mobilu |
| [`prehled-mobil.html`](prehled-mobil.html) | Přehled na mobilu s horní lištou a spodní navigací |
| [`prehled-mobil-obdobi.html`](prehled-mobil-obdobi.html) | Přehled na mobilu s obdobím Vlastní |
| [`prehled-mobil-vyber.html`](prehled-mobil-vyber.html) | Výběr na mobilu s hledáním |
| [`prehled-mobil-kalendar.html`](prehled-mobil-kalendar.html) | Kalendář na mobilu |
| [`kalendar.html`](kalendar.html) | Pole dne, pole období a kalendář v jejich stavech |
| [`strankovani-nacitani.html`](strankovani-nacitani.html) | Seznam při načítání další stránky |
| [`import.html`](import.html) | Import: stav zdrojů |
| [`import-portu.html`](import-portu.html) | Zdroj ze souboru: nahrání, účty a historie běhů; Revolut má stejnou stavbu |
| [`import-trading212.html`](import-trading212.html) | Zdroj, který se stahuje sám: stav, účty a historie běhů |
| [`import-trezor.html`](import-trezor.html) | Trezor: nahrání exportů, stažení z veřejných adres, ceny a kurzy a historie běhů |
| [`import-akcie.html`](import-akcie.html) | Zaměstnanecké akcie: počty kusů a zápisy |
| [`import-ceny.html`](import-ceny.html) | Ceny a kurzy: zdroje, aktiva bez ceny a historie běhů |
| [`import-presuny.html`](import-presuny.html) | Přesuny: nespárované, potvrzené ručně a spárované automaticky |
| [`import-mobil.html`](import-mobil.html) | Seznam podstránek Importu na mobilu |
| [`import-trading212-mobil.html`](import-trading212-mobil.html) | Stránka zdroje na mobilu |
| [`import-presuny-mobil.html`](import-presuny-mobil.html) | Přesuny na mobilu |
| [`nastaveni-stitky.html`](nastaveni-stitky.html) | Nastavení: štítky |
| [`nastaveni-pripojeni.html`](nastaveni-pripojeni.html) | Nastavení: klíče Trading 212 a služby pro BNB Smart Chain |
| [`nastaveni-adresy.html`](nastaveni-adresy.html) | Nastavení: adresy peněženky |
| [`nastaveni-ucet.html`](nastaveni-ucet.html) | Nastavení: uživatel, soukromý režim a změna hesla |
| [`nastaveni-mobil.html`](nastaveni-mobil.html) | Seznam podstránek Nastavení na mobilu |
| [`prihlaseni.html`](prihlaseni.html) | Přihlašovací stránka |
| [`prihlaseni-mobil.html`](prihlaseni-mobil.html) | Přihlašovací stránka na mobilu s chybou přihlášení |

Zdrojem předloh je návrhové plátno v Claude; tyhle soubory jsou jeho vyexportovaná podoba.
Předlohy `prehled*.html` a `graf-*.html` jsou statické snímky aplikace se smyšlenými daty; graf je
v nich obrázek.
Změna vzhledu vymění předlohu celou a upraví SDD-002 ve stejném pull requestu. Obsah stránek
upřesňuje SDD dané agendy, přihlášení [SDD-003](../sdd/sdd-003-prihlaseni.md).
