# SDD-007 — Přehled, Import a Nastavení

- **Stav:** platí
- **Související SDD:** [002](sdd-002-vzhled.md), [004](sdd-004-evidence-investic.md),
  [005](sdd-005-ukazatele.md), [006](sdd-006-zdroje-dat.md)

## Rozsah

Co ukazují stránky Přehled, Import a Nastavení, v jakých stavech a jak se ovládají. Výpočet
ukazatelů patří [SDD-005](sdd-005-ukazatele.md), stránka Transakce a detaily
[SDD-008](sdd-008-transakce-a-detaily.md), stránka Projekce [SDD-009](sdd-009-projekce.md), stránka Alokace [SDD-010](sdd-010-alokace.md), stránka Srovnání [SDD-011](sdd-011-srovnani.md), stránka Příjmy [SDD-012](sdd-012-prijmy.md), stránka Daně [SDD-013](sdd-013-dane.md),
nahrávání a stahování
[SDD-006](sdd-006-zdroje-dat.md), přihlášení a změna hesla [SDD-003](sdd-003-prihlaseni.md),
vzhled, komponenty a soukromý režim [SDD-002](sdd-002-vzhled.md).

## Popis

### Navigace

Aplikace má Přehled, Transakce, Analýzy, Import a Nastavení, v tomto pořadí i v dolním menu na
mobilu. Přehled je úvodní stránka. Analýzy mají podstránky Alokace, Projekce, Srovnání, Příjmy a Daně. Import má podstránky Stav zdrojů, Portu, Trading 212, Revolut, Trezor, Zaměstnanecké akcie, Ceny a kurzy a Přesuny.
Nastavení má podstránky Štítky, Připojení, Adresy peněženky, Předpoklady projekce a Účet.

Zdroj v navigaci nese tečku svého stavu: zelenou v pořádku, žlutou při varování nebo starých
datech, červenou po selhání posledního běhu. Přesuny nesou počet nespárovaných přesunů.

### Přehled: výběr a období

Výběr je v panelu vlevo vedle grafu, období v hlavičce stránky. Na mobilu je období pod nadpisem
stránky. Výběr má dva režimy, Štítky a Portfolia. Platí vždy právě jeden a přepíná se v panelu pod
jeho nadpisem. Stránka se otevře v režimu Štítky; když žádný štítek není, v režimu Portfolia a
přepínač se neukáže.

Bez zaškrtnutí platí výběr celý: všechna portfolia. Zaškrtnutí výběr zúží na zaškrtnuté. Stránka se
otevře bez zaškrtnutí. Záhlaví panelu říká Vše, nebo kolik je zaškrtnuto z kolika. Bez zaškrtnutí
nabízí panel Vybrat vše, které zaškrtne všechny řádky včetně Bez štítku; se zaškrtnutím Zrušit
filtr, které odškrtne vše. Tlačítko je celý řádek panelu s textem uprostřed. V režimu Štítky stojí
pod seznamem nad blokem Ve výběru, v režimu Portfolia v patě panelu.

V režimu Štítky má panel řádek za každý štítek se zaškrtávátkem a počtem jeho portfolií. Řádek
Bez štítku vybírá portfolia bez štítku a ukáže se, jen když nějaké je. Vybraná jsou portfolia
všech zaškrtnutých štítků; portfolio s více štítky se počítá jednou. Pod seznamem je blok Ve
výběru s počtem vybraných portfolií po platformách.

V režimu Portfolia má panel strom platforma, účet, portfolio se zaškrtávátky. Zaškrtnutí
platformy nebo účtu zaškrtne vše pod ním; platforma a účet ukazují, že je pod nimi zaškrtnuta
jen část, a platforma počet zaškrtnutých portfolií z celku. Úrovně, které nic nerozlišují,
strom vynechává podle členění v [SDD-004](sdd-004-evidence-investic.md).

Hledání v panelu zúží seznam na řádky, které hledaný text obsahují, a text v nich zvýrazní;
u portfolií zůstávají vidět nadřazené řádky. Nerozlišuje velká a malá písmena ani háčky a čárky
a zaškrtnutí nemění. Hledání bez výsledku to řekne a nabídne hledání smazat.

Změna zaškrtnutí platí hned. Na mobilu panel otevírá tlačítko se shrnutím výběru a změna platí
po potvrzení. Podnadpis stránky shrnuje výběr, například Vše, 49 portfolií nebo 2 z 5 štítků,
34 portfolií.

Období je Vlastní, Od začátku, Letos, 12 měsíců, 3 měsíce nebo Měsíc; výchozí je Od začátku. Od
začátku začíná první transakcí výběru, Letos prvním dnem roku; 12 měsíců, 3 měsíce a Měsíc začínají
dnem po stejném dni o 12, 3 a 1 měsíc dříve; všech pět končí dneškem. Vlastní má vlevo od přepínače
pole se dny Od a Do pro libovolný rozsah dní do dneška; jiné období pole nemá. Den jde napsat i vybrat v kalendáři,
který vybírá celé měsíce a přepnout jde na dny. Kalendář začíná první transakcí výběru. Období
z celých měsíců začíná prvním dnem prvního měsíce, nejdřív první transakcí, a končí posledním dnem
posledního, v aktuálním měsíci dneškem.
Poslední den období je den, ke kterému Přehled počítá. Den se píše i ukazuje ve tvaru 9. 12. 2026.

Režim, zaškrtnutí a období jsou součástí adresy stránky. Adresa otevře Přehled se stejným výběrem;
výchozí stav adresu nemění a štítek nebo portfolio, které už není, adresa přeskočí. Tlačítko vpravo
od období adresu zkopíruje. Jinak si stránka režim ani zaškrtnutí nepamatuje.

Po změně výběru nebo období zůstává předchozí obsah vidět zešedlý a neaktivní, dokud nedorazí
nový.

### Přehled: ukazatele

Vedle grafu jsou dlaždice s ukazateli výběru k poslednímu dni období:

| Dlaždice | Obsah |
| --- | --- |
| Hodnota | hodnota ke dni, zisk a časově vážený výnos za období; u dneška čas, ze kterého jsou ceny |
| Investováno | investovaná částka ke dni |
| Zisk | zisk za období; u jiného období než Od začátku menším písmem zisk od začátku |
| Vklady | vklady celkem do dne |
| Výběry | výběry celkem do dne |
| Peněžně vážený výnos | výnos za období, menším písmem výnos od začátku |
| Časově vážený výnos | výnos za období, menším písmem výnos od začátku |

Výnos od začátku za dobu delší než rok je roční. Ukazatel, který nejde spočítat, ukáže pomlčku.
Dlaždice obou výnosů nesou nápovědu s krátkou definicí.

Graf má čtyři pohledy, každý ve své barvě: Hodnota (hodnota a investovaná částka), Zisk (zisk za
období), Výnos (časově vážený výnos za období) a Vklady (sloupce po kalendářních měsících). Velké
číslo nad grafem ukazuje hodnotu pohledu k poslednímu dni, u Vkladů součet za období. Nad grafem
jsou dva řádky: záložky pohledů, čas cen a Přičíst výběry; pod nimi velké číslo s pilulkou
doplňkových čísel, název období s jeho prvním a posledním dnem a vpravo legenda. Části pilulky
odděluje svislá čára a každá nese tooltip s názvem hodnoty. Den pod ukazatelem nebo prstem ukáže své
datum a hodnoty pohledu. Pohled je součástí adresy.

V pohledu Hodnota přepínač Přičíst výběry přičte k hodnotě v grafu i ve velkém čísle odchozí toky za
období a k investované částce investovanou částku, která s nimi odešla; skutečná hodnota zůstává
slabou čarou. Dlaždice ukazují dál skutečné hodnoty, přičtená částka je třetí částí pilulky.
Přepínač je vypnutý a je součástí adresy. Pod grafem Hodnota leží pruh se značkami odchozích toků;
blízké značky se slijí do jedné s počtem. Značka pod ukazatelem, s fokusem klávesnice nebo po dotyku
ukáže den, portfolio a částku, u spárovaného přesunu cílové portfolio; kliknutí myší na značku více
dní přiblíží jejich úsek. Tažením myší v grafu se vybere úsek dní, ve Vkladech úsek aspoň dvou
měsíců; po puštění se období přepne na Vlastní s vybraným Od a Do. Klávesa Esc tažení zruší. Po
přiblížení stojí u rozsahu dní tlačítko Zpět s názvem období, které bylo zvoleno před přiblížením, a
vrátí ho. Dotykem se úsek nevybírá.

V pohledu Vklady má každý měsíc období sloupec příchozích toků nahoru a odchozích toků dolů;
měsíc, který období zabírá jen zčásti, je šrafovaný. Čárkovaná čára ukazuje průměrný vklad za
měsíc: příchozí toky za období dělené délkou období v měsících, část měsíce poměrně podle dní. Pod
velkým číslem jsou výběry za období a průměrný vklad za měsíc. Měsíc pod ukazatelem nebo prstem
ukáže vklady, u přesunů přímé vklady a přesuny podle zdrojového portfolia, výběry a jejich rozdíl.
Přepínač Přičíst výběry je v pohledech Zisk, Výnos a Vklady skrytý a drží své místo.

Dlaždice, graf a varování jsou v obou režimech výběru stejné; liší se jen tabulka. V režimu
Portfolia má tabulka řádek za každé portfolio výběru: portfolio s platformou a účtem, hodnota,
podíl, investováno, zisk od začátku v korunách a v procentech z investovaného (při investovaném
nule nebo méně pomlčka), časově vážený výnos za období a den dat. Vypínač Skrýt
prázdná skryje portfolia s nulovou hodnotou a ukáže jejich počet; je zapnutý. V režimu Štítky má
tabulka řádek za každý štítek výběru včetně Bez štítku, bez zaškrtnutí za všechny: název a tytéž
ukazatele za všechna portfolia štítku dohromady. Den dat štítku je nejstarší den dat jeho
portfolií. Štítek bez portfolií má nulové částky a den dat pomlčku. Podíl je hodnota řádku dělená
hodnotou výběru. Tabulka nemá řádek součtu.

Přepínač nad tabulkou volí mezi tabulkou režimu výběru a tabulkou Aktiva, v režimu Štítky i
tabulkou Portfolia s portfolii vybraných štítků; volba je součástí adresy. Přepnutí režimu vrátí
tabulku Portfolia režimu Štítky na tabulku Štítky.
Tabulka Aktiva má řádek za každé aktivum výběru, stejné aktivum z více portfolií jedním řádkem:
aktivum s názvem, druhem a počtem portfolií, kusy, průměrná nákupní cena, cena, hodnota, podíl,
nerealizovaný zisk v korunách, nerealizovaný zisk v procentech a realizovaný zisk za období, každý
ve vlastním sloupci. Řádek jde rozbalit na portfolia, která aktivum drží, s týmiž sloupci kromě
ceny a podílu. V úzké kartě tabulka nemá cenu ani podíl. Volba druhu zúží tabulku na Akcie a ETF, Krypto nebo Hotovost a je součástí adresy.
Volba měny zúží tabulku na měny kotace aktiv nebo Krypto, kombinuje se s volbou druhu a je součástí
adresy; ukáže se, má-li tabulka aspoň dvě měny.
Vypínač Skrýt prodaná skryje aktiva s nulovými kusy a ukáže jejich počet; je zapnutý.

Řádek štítku, portfolia i aktiva je odkaz na jeho detail a nese na konci šipku; najetí myší ho
zvýrazní. Rozbalení aktiva je samostatné tlačítko a stránku neopouští. Na mobilu je řádek karta
se šipkou.

Tabulka se řadí kliknutím na záhlaví sloupce; druhé kliknutí pořadí obrátí. Na mobilu se sloupec
a směr volí nad seznamem. Výchozí je hodnota sestupně, i po přepnutí režimu nebo tabulky.

Čísla se zaokrouhlují jen při zobrazení. Velká čísla jsou celá, malá mají dost platných číslic.
Nenulová hodnota se nikdy neukáže jako nula. Koncové nuly odpadají kromě haléřů a centů.

- Částka v Kč: od 100 Kč celé koruny s mezerou mezi tisíci (1 476 Kč). Pod 100 Kč haléře, jen
  když nějaké jsou (49 Kč, 0,40 Kč). Pod 0,01 Kč dvě platné číslice (0,0012 Kč).
- Cena za kus v Kč: od 1 000 Kč celé koruny, pod tím čtyři platné číslice (84,37 Kč, 0,4012 Kč).
- Částka v cizí měně: dvě desetinná místa (60,82 EUR), pod 0,01 dvě platné číslice.
- Cena za kus v cizí měně: dvě desetinná místa, pod 1 čtyři platné číslice (0,4012 USD).
- Počet kusů: nejvýš čtyři desetinná místa, pod jeden kus čtyři platné číslice (0,002581).
  Zaokrouhlený počet v tabulce ukáže přesný v tooltipu; Přesuny ukazují počet přesně. Jiná čísla
  tooltip s přesnou hodnotou nemají.
- Procento změny, zisku a podílu: znaménko (u podílu ne) a jedno desetinné místo, pod 1 % dvě
  platné číslice (+0,042 %). Roční výnos dvě desetinná místa, pod 0,01 % dvě platné číslice.
- Osy grafu mají kulaté popisky. Kurz ČNB má tři desetinná místa.

Datum má tvar 8. 12. 2026.

### Přehled: varování

Varování je krátká hláška s odkazem tam, kde se řeší:

- Nespárované přesuny: počet a odkaz na Přesuny.
- Stará data: účet, jehož den dat je o víc než 7 dní starší než poslední den období, se dnem dat
  a odkazem na stránku svého zdroje. Den dat portfolia i štítku, který je takto starý, je
  v tabulce zvýrazněný.
- Stará cena: aktivum, které výběr drží na konci období a jehož poslední uložená cena je o víc než
  7 dní starší než ten den, se dnem ceny. Seznam je zobrazený a dá se skrýt. Počítá se s poslední
  známou cenou. Aktivum bez jediné ceny patří mezi aktiva bez ceny.
- Skok ceny: aktivum, které výběr drží na konci období a jehož uložená cena z posledních 14 dní je
  aspoň 1,8násobek předchozí, nebo naopak, s odkazem na detail aktiva. Dělení akcií uložené mezi
  oběma cenami se z poměru vyjme. Cena se ukládá a počítá, nic se nezadržuje; varování zmizí po
  14 dnech nebo opravou ceny.
- Aktiva bez ceny: počet a odkaz na Ceny a kurzy. Počítají se s hodnotou nula a časově vážený výnos
  vynechá dny, kdy se s nimi obchoduje, mění se jejich množství nebo dostanou první cenu.

Den dat portfolia je den posledního úspěšného nesmazaného nahrání nebo stažení transakcí jeho účtu.
Nahrání AnyCoinu den dat nemění. Účet s ručním zápisem má dnem dat dnešek.

### Přehled: akce a stavy

Tlačítko odkazu a Stáhnout ceny jsou ikony s tooltipem a mají s polem Od–Do a přepínačem období
stejnou výšku. Stáhnout ceny spustí stažení a po něm Přehled obnoví. Bez jediné transakce ukáže
Přehled prázdný stav s odkazem do Importu. První načtení a chyba načtení mají vlastní stav; chyba
nabídne nový pokus.

### Import: stav zdrojů

Stránka ukazuje za každý zdroj jeho účty, čas a výsledek posledního běhu, den dat, stav a hlavní
akci: nahrát soubor, stáhnout teď nebo nový zápis. Řádek vede na stránku zdroje. Nad seznamem je
počet zdrojů v pořádku, čas posledního a dalšího stažení a počet nespárovaných přesunů s odkazem
na Přesuny. Stáhnout vše teď vyžádá stažení všech automatických zdrojů.

### Import: stránka zdroje

Každý zdroj má stránku se stejnou stavbou: nahoře stav a hlavní akce přes celou šířku, u Trezoru
vedle sebe nahrání souborů a stažení z adres, pod tím historie běhů jen tohoto zdroje. Stav cen
a kurzů je jen na stránce Ceny a kurzy.

Historie běhů je od nejnovějšího a stránkuje se po 20: čas, účet nebo zdroj, výsledek, počet
nových řádků a poznámka s chybou nebo prvním varováním. Běh s více varováními má v poznámce
odkaz s počtem dalších, který ukáže všechna varování v modalu; stejně je to u posledního běhu
na kartách zdrojů. Výsledek je V pořádku, S varováním, Odmítnuto
u nahrání, které soubor odmítlo, Selhalo u stažení, které selhalo, a Smazáno u smazaného běhu.
Poznámka selhaného stažení říká, že zdroj odmítl přístup (HTTP 401 a 403) nebo příliš mnoho
požadavků (HTTP 429).
U zdroje, který se stahuje sám, vypínač Skrýt běhy beze změn skryje úspěšná stažení bez nových
řádků a bez varování a ukáže jejich počet; je zapnutý. Historie se obnoví po nahrání, po stažení
a tlačítkem.

Poslední úspěšný nesmazaný běh účtu, který přidal transakce, jde smazat: nahrání souboru
i stažení z Trading 212 a z veřejných adres. Smazání se potvrzuje v modalu, který říká, co se
odebere. Odebere transakce, které běh přidal, a portfolia, která tím zůstanou prázdná; účet,
aktiva a ceny zůstanou. Přesun spárovaný s odebranou transakcí čeká na druhou stranu znovu.
Smazání nahrání AnyCoinu vrátí jeho spárované příchody mezi nespárované. Smaže i řádky běhu, jak
přišly ze souboru nebo ze zdroje. Běh zůstane v historii jako Smazáno a smazat jde pak předchozí
běh účtu. Smazané stažení přinese další stažení znovu.
Stažení cen a kurzů smazat nejde.

### Import: účty

Stránky Portu, Trading 212, Revolut, Trezor a Zaměstnanecké akcie mají kartu Účty se všemi účty
platformy: název, u zaměstnaneckých akcií symbol akcie, a počet portfolií. Účet jde přejmenovat
v modalu; název je v platformě jedinečný. Účet Trading 212 přejmenovat nejde. Účet jde smazat;
smazání se potvrzuje v modalu, který vyjmenuje, co zmizí: portfolia, transakce, běhy v historii
importů, adresy peněženky, rozpojené přesuny jiných účtů a nákupy AnyCoinu bez příchodu. Smaže
se účet, jeho portfolia s transakcemi a štítky portfolií, všechny jeho běhy i se surovými řádky,
adresy peněženky a zdanění přidělení. Přesun jiného účtu spárovaný s jeho transakcí čeká na
druhou stranu znovu. Štítky, aktiva a ceny zůstanou. Účet, jehož zdroj se právě stahuje, smazat
nejde a stránka to hned řekne. Smazaný účet Trading 212 další stažení
založí znovu a stáhne celou historii.

### Import: nahrání souboru

Kde je jen jeden účet, výběr účtu se nenabízí a stránka ten účet jen jmenuje; platí to pro
všechna nahrávání a zápisy. Nový účet jde založit i tak.

Portu a Revolut se nahrávají na své stránce, export AnyCoinu a export z Trezor Suite na stránce
Trezor; předvolen je AnyCoin. Uživatel vybere účet zdroje, nebo založí nový v modalu zadáním
názvu, a přiloží soubor CSV do 5 MB přetažením nebo výběrem. Větší soubor stránka odmítne před
odesláním. U Trezoru jde přiložit až 20 souborů najednou; uloží se všechny, nebo žádný. AnyCoin
se nahrává k účtu Trezor.

U souboru Portu, ve kterém chybí uložené řádky jeho období, se nic neuloží a modal „Nahrát
soubor?“ ukáže jejich počet, první tři a počet nových řádků. „Přesto nahrát“ pošle soubor znovu
s potvrzením, „Nenahrávat“ nechá soubor vybraný.

Výsledek nahrání se ukáže v modalu: počet nových a už známých transakcí, nová portfolia, nová
aktiva, spárované přesuny, přesuny čekající na druhou stranu a varování. Čekající přesun je
vypsán se dnem a protistranou a modal nabízí otevřít Přesuny. Odmítnutý soubor ukáže, že se nic
neuložilo, a řádek s důvodem, u Trezoru i soubor. U výpisu Revolut ukáže výsledek místo portfolií
a přesunů aktiva bez zdroje ceny. U Trezoru ukáže navíc tokeny, které neuložil. U AnyCoinu ukáže
počet nových a známých nákupů, nákupy spárované s příchodem a nákupy, které na příchod čekají.

### Import: Trading 212

Stránka ukazuje, zda je klíč nastaven, výsledek a čas posledního stažení, počet nových transakcí,
varování a čas dalšího plánovaného stažení. Stáhnout teď stažení vyžádá; proběhne na serveru
a stránka do jeho konce ukazuje, že se stahuje. Bez klíče stránka odkáže na Připojení a stažení
nenabízí.

Karta Události k zapsání je vidět, jen když fúze nebo spin-off čeká nebo je zapsaná. Řádek nese
den, událost, co se stalo a stav. Čekající událost se zapíše v modalu, předvyplněném z provedení:
původní titul z držených ke dni události, nový titul, kusy, u spin-offu podíl pořizovací ceny,
u fúze odepsané kusy a nepovinný doplatek, a přepínač převzetí dne nabytí, zapnutý. Zapsanou událost
jde upravit a po potvrzení smazat; smazaná znovu čeká.

### Import: Trezor

Stránka ukazuje výsledek a čas posledního stažení z veřejných adres, počet nových transakcí,
varování, čas dalšího plánovaného stažení a sítě s počtem adres. Stáhnout teď stažení vyžádá;
proběhne na serveru a stránka do jeho konce ukazuje, že se stahuje. Bez zadaných adres stránka
odkáže na Adresy peněženky a stažení nenabízí.

### Import: zaměstnanecké akcie

Uživatel vybere účet, nebo založí nový v modalu. V modalu hledá akcii podle názvu nebo symbolu
v nabídce výsledků Yahoo Finance, nebo symbol napíše celý. Vybranou akcii aplikace ověří
a ukáže její název, burzu, měnu a poslední cenu; neověřenou akcii odmítne s důvodem. Název
účtu se předvyplní názvem firmy. Stránka ukazuje akcii účtu, počet kusů v držení a jejich
hodnotu a seznam zápisů od nejnovějšího: den, druh, kusy a u prodeje cenu a poplatek. Kusy se
ukazují přesně. Nový zápis se zadává v modalu: přidělení nebo prodej, den a počet kusů (u prodeje
smí být zlomek s desetinnou čárkou), u prodeje i cena za kus a poplatek
v měně akcie. Den je předvyplněn dneškem. Zápis jde smazat;
smazání se potvrzuje v modalu. Odmítnutý zápis ukáže důvod a nic neuloží. Pod zápisy je karta
Zdanění přidělení: rok, způsob, mezní sazba, příjem z přidělení a daň a pojistné; rok se přidá
nebo upraví v modalu ([SDD-013](sdd-013-dane.md)). Nastavený rok jde smazat v řádku tabulky;
smazání se potvrzuje v modalu.

### Import: ceny a kurzy

Každý zdroj cen a kurzů ukazuje výsledek a čas posledního stažení, počet nových řádků, rozsah
a varování. ČNB, ČSÚ a Yahoo Finance uvádějí i počet benchmarků Srovnání, které stahují. Stránka ukazuje čas dalšího plánovaného stažení a aktiva bez ceny s jejich portfolii.
Stáhnout teď spustí stažení a po dobu běhu ukazuje průběh; běží-li už jiné stažení, stránka to
řekne.

Nahrání, které přidá transakce, spustí na serveru hned stažení cen. Přehled do jeho konce ukazuje,
že se stahuje, a po něm se obnoví. Stránka zdroje po nahrání nebo stažení ukáže v hlavičce odkaz
na Ceny a kurzy: do konce stažení „Stahuji ceny nových transakcí“, po něm „Ceny stažené“. Na mobilu
plave nad dolním menu.

### Import: přesuny

Stránka má tři oddělené seznamy od nejnovějšího, každý stránkovaný po 20.

Nespárované jsou přesuny bez druhé strany, o kterých uživatel nerozhodl: den, portfolio s účtem,
směr, množství a hodnota dne v korunách; přesun kryptoměny, jehož zdroj zná transakci na
blockchainu, má odkaz na ni v prohlížeči blockchainu. Do rozhodnutí se odchod počítá jako výběr
a příchod jako vklad. Příchod jde potvrdit jako vklad, odchod jako výběr. Odchod kryptoměny jde
v modalu spojit jako výměnu s nespárovaným příchodem jiné mince téhož účtu ze stejného nebo
následujícího dne.

Potvrzené ručně jsou přesuny, o kterých uživatel rozhodl: tytéž údaje a zda jde o vklad, výběr
nebo výměnu za jinou minci; výměna hodnotu dne nemá. Vrátit rozhodnutí zruší a přesun je znovu
nespárovaný; u výměny obě její strany.

Spárované automaticky jsou přesuny, které aplikace spojila sama, a příchody spárované s nákupem
z AnyCoinu: den, odkud a kam, množství, hodnota dne a odkaz na transakci; u nákupu z AnyCoinu
zaplacená částka. Seznam je jen k nahlédnutí.

### Nastavení: štítky

Štítek má jen název do 50 znaků; dva štítky nemají stejný název, velká a malá písmena se liší.
Seznam ukazuje u štítku počet a názvy jeho portfolií. Štítek se zakládá i upravuje v jednom
modalu: název a strom platforma, účet, portfolio se zaškrtávátky a hledáním. Smazání se potvrzuje
v modalu a odebere jen přiřazení, portfolia zůstanou. Portfolio může mít víc štítků i žádný.

### Nastavení: připojení

Stránka ukazuje za Trading 212 a za službu pro Ethereum a BNB Smart Chain, zda je klíč nastaven, kdy byl
nastaven a výsledek jeho posledního použití. Klíč se zadává v modalu a před uložením se ověří
zkušebním dotazem u služby; neplatný klíč se neuloží. Uložený klíč stránka už neukáže, jen
poslední tři znaky klíče API. Klíč jde vyměnit, znovu ověřit a smazat; smazání se potvrzuje
v modalu a zastaví stahování, stažená data zůstanou. Když nasazení nemá šifrovací klíč, stránka
to řekne a klíč uložit nejde.

### Nastavení: adresy peněženky

Seznam ukazuje síť, adresu, účet, čas a výsledek posledního čtení každého zápisu. Adresa se
přidává v modalu: účet Trezor, nebo nový zadáním názvu, síť a adresa, u Bitcoinu veřejný klíč
účtu. Adresu, která síti neodpovídá nebo už zadaná je, modal odmítne s důvodem. Adresa jde
smazat; smazání se potvrzuje v modalu a transakce nemaže.

### Nastavení: předpoklady projekce

Stránka ukazuje pro každý druh aktiv roční výnos a volatilitu v procentech s výchozí hodnotou
pod polem a počet měsíců historie, které váží jako předpoklad, s váhou deseti let historie.
Uložit uloží vše najednou; pole mimo meze uložení zastaví s důvodem. Obnovit výchozí vrátí
výchozí hodnoty. Výpočet je v [SDD-009](sdd-009-projekce.md).

### Nastavení: účet

Stránka ukazuje přihlášeného uživatele, přepínač soukromého režimu a změnu hesla.

## Rozhodnutí

- Konec období: volitelný den „Ke dni“ / dnešek. Platí dnešek; jiný poslední den má jen období
  Vlastní.
- Umístění výběru: lišta nad obsahem / sloupec přes celou výšku / panel vedle grafu. Platí panel
  vedle grafu; tabulka má celou šířku.
- Prázdný výběr: nic neukázat / ukázat vše. Platí vše; zaškrtnutí výběr zužuje.
- Použití výběru portfolií: po potvrzení / hned. Platí hned; na mobilu po potvrzení.
- Dlaždice zisku a výnosů: jen období / období a celá historie. Platí obojí, období velkým číslem.
- Den dat portfolia: den poslední transakce / den posledního úspěšného nahrání nebo stažení.
  Platí nahrání nebo stažení; portfolio bez pohybu není zastaralé.
- Upozornění na stará data: hned / po 7 dnech. Platí po 7 dnech.
- Založení účtu Portu, Revolut a Trezor: v Nastavení / u nahrání. Platí u nahrání; účet Trezor jde
  založit i u adres peněženky.
- Rozhodnutí o přesunu a jeho vrácení: na Přehledu / na stránce Přesuny. Platí Přesuny; Přehled
  nese jen hlášku s odkazem.
- Automaticky spárované přesuny: neukazovat / ukázat v seznamu potvrzených / ukázat zvlášť. Platí
  zvlášť; nejsou rozhodnutím uživatele.
- Historie běhů: jeden seznam všech zdrojů / u každého zdroje jeho běhy. Platí u zdroje.
- Smazání běhu: kteréhokoli / jen posledního nesmazaného běhu účtu. Platí poslední; starší
  nahrání drží i řádky, které pozdější soubor přeskočil jako známé.
- Smazání stažení: nejde / jde, i když ho další stažení přinese znovu. Platí jde.
- Smazaný běh: zmizí z historie / zůstane jako Smazáno. Platí zůstane.
- Výběr: štítky a portfolia zároveň / jeden režim. Platí jeden režim; řádky tabulky jsou pak
  stejného druhu.
- Řádek Celkem: ponechat / zrušit. Platí zrušit; součet ukazují dlaždice a v režimu Štítky by
  portfolio s více štítky bylo v součtu řádků víckrát.
- Přiřazení štítků: u portfolia / u štítku. Platí u štítku.
- Pamatování režimu a výběru: v zařízení / v adrese / nikde. Platí v adrese; odkaz jde zkopírovat
  a bez něj stránka začíná štítky a vším.
- Propad grafu při výběru: zaškrtávátko / pohledy grafu. Platí pohledy Hodnota, Zisk a Výnos;
  výběry jde v pohledu Hodnota přičíst zpět.
- Začátek zisku a výnosu v grafu: od začátku historie / od začátku období. Platí od začátku
  období; konec grafu odpovídá dlaždici.
- Přesun do portfolia mimo výběr v grafu: přesun / výběr. Platí výběr; má značku a přičte se.
- Přesun z portfolia mimo výběr ve Vkladech: přesun / vklad. Platí vklad.
- Průměrný vklad za měsíc: za celé měsíce / poměrně podle dní. Platí poměrně podle dní.
- Výběr úseku v grafu: na všech zařízeních / jen myší. Platí jen myší; dotyk v grafu ukazuje
  hodnoty dne.
- Klíče zdrojů: v nasazení / v Nastavení. Platí Nastavení.
- Aktiva na Přehledu: vlastní stránka / přepínač tabulky. Platí přepínač; výběr, období, graf
  a dlaždice zůstávají.

## Dopady

- [SDD-002](sdd-002-vzhled.md): komponenty, ze kterých se stránky skládají, a soukromý režim.
- [SDD-006](sdd-006-zdroje-dat.md): záznam každého nahrání a stažení je zdrojem historie běhů;
  klíče zdrojů se ukládají zašifrované.
