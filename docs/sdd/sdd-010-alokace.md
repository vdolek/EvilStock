# SDD-010 — Alokace

- **Stav:** platí
- **Související SDD:** [002](sdd-002-vzhled.md), [005](sdd-005-ukazatele.md),
  [007](sdd-007-prehled-a-import.md), [008](sdd-008-transakce-a-detaily.md)

## Rozsah

Jak stránka Alokace dělí hodnotu výběru na díly a co ukazuje. Výběr portfolií a štítků
a období patří [SDD-007](sdd-007-prehled-a-import.md), hodnota [SDD-005](sdd-005-ukazatele.md),
detaily, na které díly vedou, [SDD-008](sdd-008-transakce-a-detaily.md).

## Popis

### Výběr a období

Alokace je první podstránka Analýz. Má výběr Štítky a Portfolia, období, tlačítko Stáhnout ceny a odkaz na výběr jako
Přehled a sdílí s ním výběr a období v adrese. Volba Rozdělit podle a jednotka grafu jsou
součástí adresy.

### Díly

Rozdělit podle volí, na jaké díly se hodnota výběru dělí:

- Druh aktiva: ETF a fondy, Akcie, Krypto a Hotovost. Hotovost je hotovost u brokerů
  v kterékoli měně.
- Měna: měna kotace aktiva, hotovost ve své měně, kryptoměny jedním dílem Krypto. Díl měny
  ukazuje počet aktiv a hodnotu hotovosti.
- Platforma, Účet, Portfolio: portfolia výběru podle místa, kde leží.
- Štítek: v režimu Štítky každý štítek výběru včetně Bez štítku, v režimu Portfolia každý
  štítek, který má aspoň jedno vybrané portfolio, a Bez štítku, má-li ho některé vybrané
  portfolio. Hodnota štítku je hodnota jeho vybraných portfolií.
- Aktivum: stejné aktivum ze všech vybraných portfolií jedním dílem, jako tabulka Aktiva.

Hodnota dílu je jeho hodnota v korunách, podíl je hodnota dílu dělená hodnotou výběru. Díl je
vše, co mělo v období aspoň jeden den nenulovou hodnotu. Díly jsou seřazené podle hodnoty ke
konci období sestupně. Portfolio může mít více štítků, takže součet podílů štítků může
přesáhnout 100 %.

### Rozložení

Karta Rozložení ukazuje stav ke konci období. Každý díl s nenulovou hodnotou je řádek s barvou,
názvem, hodnotou, podílem a pruhem. S nejvýš 8 díly je vedle seznamu koláč s hodnotou výběru
uprostřed; najetí na výseč nebo řádek zvýrazní obojí a ukáže díl, hodnotu a podíl. S více než
8 díly koláč chybí, prvních 8 dílů má barvu a zbytek je šedý řádek Ostatní s počtem dílů, který
jde rozbalit. U štítků koláč chybí vždy; nad seznamem je věta, že se ukazuje každý štítek
s aspoň jedním vybraným portfoliem, a součet podílů. Záporný díl je jen v seznamu se záporným
podílem.

Řádek je odkaz se šipkou: štítek, portfolio a aktivum na svůj detail, platforma a účet na
Přehled v režimu Portfolia s jejich vybranými portfolii, druh aktiva na Přehled s tabulkou
Aktiva a volbou druhu, měna na Přehled s tabulkou Aktiva a volbou měny. ETF a fondy i Akcie otevřou volbu Akcie a ETF. Hotovost v rozdělení podle
aktiva odkaz nemá.

### Vývoj rozložení

Graf ukazuje díly po dnech celého období. Přepínač volí Podíl v % a Hodnota v Kč. Díly se
skládají na sebe: v procentech do 100 % součtu kladných dílů dne, v korunách do hodnoty výběru.
Kreslí se prvních 8 dílů a součet ostatních jako Ostatní. Štítky jsou čáry místo skládaných ploch,
v procentech podíl na hodnotě výběru. Ukazatel nad dnem ukáže každý díl s hodnotou a podílem.
Tažením myší se přiblíží úsek dní jako na Přehledu, i s tlačítkem Zpět. Plochy jsou tlumené
s výraznou horní hranou v barvě dílu.

Najetí na díl v seznamu, koláči, legendě grafu nebo v grafu zvýrazní tentýž díl ve všech
a ostatní ztlumí.

### Vliv kurzu

V rozdělení podle měny je pod grafem karta Vliv kurzu za období. Dlaždice ukazují Zisk za období
a jeho části cena, výnosy a poplatky a kurz podle [SDD-005](sdd-005-ukazatele.md). Tabulka má řádek
za každý díl a řádek Celkem: kurz ČNB na konci dne před obdobím, kurz ke konci období, jeho
změnu, hodnotu, zisk za období a tři části. Koruna a krypto mají místo kurzu pomlčku. Graf ukazuje
kurz načítaný po dnech období, Celkem a každou cizí měnu; ukazatel nad dnem a zoom tažením jako
u Vývoje rozložení. Bez cizí měny graf chybí.

### Barvy

Díly mají kategorickou paletu osmi barev a šedou pro Ostatní. Druh aktiva má barvu pevnou:
ETF a fondy první, Akcie druhou, Krypto třetí, Hotovost čtvrtou. Měna má barvu pevnou: koruna
první, euro druhou, Krypto třetí, dolar čtvrtou, další měny od páté podle pořadí a po osmé barvy chybějících pevných měn. Ostatní rozdělení barví díly
podle pořadí; koláč, seznam i graf mají stejné přiřazení.

### Mobil

Výběr je tlačítko nad obdobím, Rozdělit podle je rozbalovací seznam. Koláč je nad seznamem,
graf s přepínačem pod nimi. Vliv kurzu má tři malé dlaždice částí a pod každou měnou její kurz
a části. Částky skrývá soukromý režim.

## Rozhodnutí

- Druh aktiva: Akcie a ETF dohromady / zvlášť. Platí zvlášť; jednotlivá akcie nese jiné riziko
  než fond.
- Mnoho dílů: koláč se všemi / pruhy se zbytkem v Ostatní. Platí pruhy nad 8 díly.
- Překrývající se štítky: vynechat / ukázat s varováním. Platí ukázat s varováním a bez koláče.
- Záporný díl: v koláči / jen v seznamu. Platí jen v seznamu.
- Měna dílu: měna kotace / ručně zadaná měna expozice. Platí měna kotace; fond kotovaný v eurech
  je díl euro.

## Dopady

- [SDD-005](sdd-005-ukazatele.md): díly berou hodnotu výběru, jeho portfolií a aktiv; Vliv kurzu
  bere zisk podle měn.
- [SDD-007](sdd-007-prehled-a-import.md): navigace, sdílený výběr a volba druhu a měny tabulky
  Aktiva v adrese.
- [SDD-008](sdd-008-transakce-a-detaily.md): řádky Rozložení vedou na detaily.
