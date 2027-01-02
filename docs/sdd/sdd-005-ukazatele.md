# SDD-005 — Ukazatele

- **Stav:** platí
- **Související SDD:** [004](sdd-004-evidence-investic.md), [006](sdd-006-zdroje-dat.md)

## Rozsah

Co aplikace o investicích počítá: ocenění, ukazatele a jejich chování při přesunu. Evidence, ze
které se počítá, patří [SDD-004](sdd-004-evidence-investic.md), původ cen a kurzů
[SDD-006](sdd-006-zdroje-dat.md).

## Popis

### Výběr, den a období

Každý ukazatel se počítá pro výběr portfolií, ke zvolenému dni a jako denní řada pro graf. Výběr
je libovolná kombinace platforem, účtů a portfolií, i vše dohromady, nebo sjednocení portfolií
zvolených štítků, kde se každé portfolio počítá jednou. Vše je v korunách.

Zisk a oba výnosy se počítají za celou historii i za zvolené období; volby období popisuje
[SDD-007](sdd-007-prehled-a-import.md).

### Ocenění

Hodnota aktiva ke dni je množství krát závěrečná cena dne krát kurz ČNB dne. Den bez ceny nebo
kurzu, tedy víkend a svátek, má poslední známou. Aktivum bez jakékoli ceny má hodnotu nula
a přehled na ně upozorní.

Závěrečná cena akcie a fondu je uzávěrka burzy, na které se obchoduje, neupravená o dividendy
ani o pozdější dělení akcií.
Kryptoměna se obchoduje nepřetržitě; její závěrečná cena je cena o půlnoci světového času (UTC),
kterou den končí.

Dnešek se oceňuje poslední známou cenou a kurzem. Cena se během dne obnovuje a po skončení dne
ji nahradí závěrečná. Historie drží jednu cenu aktiva na den.

### Ukazatele

| Ukazatel | Definice |
| --- | --- |
| Hodnota | Součet hodnot všech aktiv výběru včetně hotovosti. |
| Vklady | Součet vkladů do dne. Přesuny se nepočítají. |
| Výběry | Součet výběrů do dne. Přesuny se nepočítají. |
| Investováno | Vklady minus výběry, plus přesuny do výběru a minus přesuny z výběru v pořizovací ceně. |
| Zisk | Hodnota minus investováno. |
| Peněžně vážený výnos | Roční míra, při které vklady a výběry ve svých dnech dají hodnotu ke dni. |
| Časově vážený výnos | Zřetězené denní výnosy očištěné o vklady, výběry a přesuny. |

Zisk odpovídá prodeji všeho ke dni, bez daní a prodejních poplatků. Obsahuje dividendy, úroky,
odměny, poplatky i vliv kurzů. Zisk za období je změna hodnoty minus vklady, výběry a přesuny
přes hranici výběru v hodnotě dne; přesun aktiva bez ceny v pořizovací ceně. Období, které začíná
nejpozději prvním dnem výběru, má zisk za období rovný zisku.

Denní výnos je součet hodnoty na konci dne a odchozích toků dne dělený součtem hodnoty
předchozího dne a příchozích toků dne, minus jedna. Příchozí tok je vklad a přesun do výběru,
odchozí tok výběr a přesun z výběru. Výnos nula má den, kdy je dělitel menší než jedno procento
nejvyšší hodnoty výběru na konci některého z dřívějších dní, kdy čitatel není kladný, nebo kdy
transakce výběru pohne aktivem bez ceny (i když množství na konci dne je stejné), jeho množství se
změní či aktivum dostane první cenu. V ostatní dny má aktivum bez
ceny oba dny hodnotu nula a do výnosu nezasahuje. Odchozí tok tuto nejvyšší hodnotu od dalšího dne
sníží v poměru, v jakém zmenšil výběr, nejvýš na jedno procento; den, který se kvůli aktivu bez ceny
vynechává, ji nesníží.

Oba výnosy se uvádějí za období a u období delšího než kalendářní rok také ročně. Dny před první
transakcí výběru do období výnosu nepatří, ani do délky pro roční hodnotu. Peněžně vážený výnos
počítá s čistým tokem dne: příchozí od začátku dne a odchozí do jeho konce. Nemá hodnotu u výběru,
který vyprázdnily odchozí toky: hodnota na konci období je pod jedním procentem nejvyšší hodnoty
období (hodnoty na jeho začátku a na konci jeho dnů), ale ne pod jedním procentem nejvyšší hodnoty
snížené o odchozí toky. Snižuje ji čistý odchozí tok dne v poměru, v jakém zmenšil výběr, bez
spodní meze. Propad cen bez odchozích toků tak výnos má.

Denní řady zisku za období a časově váženého výnosu začínají před prvním dnem období na nule.
Odchozí toky za období jsou výběry a přesuny z výběru od prvního dne období v hodnotě dne.
Investovaná částka, která s nimi odešla, je u výběru jeho hodnota a u přesunu pořizovací cena.
Každý odchozí tok nese den, portfolio, částku a u spárovaného přesunu cílové portfolio.
Příchozí toky za období jsou vklady a přesuny do výběru od prvního dne období v hodnotě dne. Každý
příchozí tok nese den, portfolio, částku a u spárovaného přesunu zdrojové portfolio.

### Pořizovací cena

Pořizovací cena aktiva v portfoliu je vážený průměr a vede se v korunách. Nákup ji zvýší
o zaplacenou částku včetně poplatku v kurzu dne. Vklad aktiva a přidělení akcií ji zvýší o hodnotu
dne. Prodej a přesun ven ji sníží poměrně k množství. Aktivum získané jako odměna
nebo dividenda má pořizovací cenu nula. Dělení akcií ji nemění. Výměna aktiva ji přenese
z odevzdaného aktiva na získané.

### Ukazatele aktiva

Pro aktivum výběru se počítá za každé portfolio a dohromady:

| Ukazatel | Definice |
| --- | --- |
| Kusy | Množství ke dni. |
| Pořizovací cena | Pořizovací cena držených kusů ke dni. |
| Průměrná nákupní cena | Pořizovací cena dělená kusy. |
| Nerealizovaný zisk | Hodnota minus pořizovací cena ke dni; v procentech z pořizovací ceny. |
| Realizovaný zisk | Součet za období: výnos prodeje minus pořizovací cena prodaných kusů. |
| Výnosy | Součet dividend, navrácení kapitálu a úroků aktiva za období. |
| Zisk aktiva | Změna nerealizovaného zisku za období plus realizovaný zisk a výnosy; přesun přes hranici výběru jako Zisk za období. |

Odchod aktiva, který není spárovaným přesunem, a poplatek strhnutý v kusech jsou realizací
v ceně dne. Úrok patří měně, ve které je vyplacen. Hotovost pořizovací cenu, průměrnou cenu ani
nerealizovaný a realizovaný zisk nemá. Aktivum sloučené z více portfolií sčítá kusy, pořizovací
ceny a zisky; jeho cena je hodnota dělená kusy.

### Zisk podle měn

Zisk za období se dělí na díly podle měny a každý díl na cenu, výnosy a poplatky a kurz. Součet
částí je zisk dílu a součet dílů je Zisk za období.

- Díl aktiva je jeho měna kotace; hotovost patří své měně. Kryptoměny jsou jeden díl Krypto bez
  ohledu na měnu kotace.
- Kurz dne je změna kurzu ČNB proti předchozímu dni krát kusy držené na konci předchozího dne krát
  cena dne v měně kotace. Má ho jen díl cizí měny; koruna a krypto kurz nemají.
- Výnosy a poplatky jsou dividendy, úroky, odměny, poplatky, daně, poplatek obchodu a rozdíl směny
  měn proti kurzu ČNB. Dividenda patří dílu svého aktiva, úrok, poplatek a daň dílu své měny,
  odměna dílu získaného aktiva, rozdíl směny dílu přijaté cizí měny, při směně do korun
  odevzdané.
- Cena je zbytek zisku dílu: pohyb cen v měně kotace a rozdíl ceny obchodu proti závěrečné ceně
  dne.
- Vklad, výběr a přesun díly nemění. Přesun přes hranici výběru v období od prvního dne výběru
  a přesouvané aktivum bez ceny přičte dílu aktiva hodnotu dne minus pořizovací cenu jako cenu.

### Přesun

- Přesun uvnitř výběru se v ukazatelích neprojeví, kromě poplatku.
- Přesun přes hranici výběru mění investovanou částku o pořizovací cenu přesouvaných aktiv;
  hotovost se přenáší v hodnotě dne.
- Zisk dosažený před přesunem prodejem, dividendou nebo poplatkem zůstává zdrojovému portfoliu.
- Oba výnosy, zisk za období a zisk aktiva berou přesun přes hranici výběru jako tok v tržní ceně dne. Výnos
  od nákupu ukáže výběr, který obsahuje obě portfolia.

## Rozhodnutí

- Investovaná částka: součet nákupů / vklady minus výběry. Platí vklady minus výběry.
- Výnos: prostý podíl zisku a vkladů / peněžně a časově vážený. Platí oba vážené; prostý podíl
  po výběru části peněz nic neříká.
- Kurz: kurz platformy / kurz ČNB. Platí ČNB; všechny platformy se oceňují stejně.
- Tok v peněžně váženém výnosu: od konce dne / čistý tok dne, příchozí od začátku dne a odchozí do
  konce. Platí druhé; jeden vklad má pak oba výnosy shodné a peníze, které týž den přišly a odešly,
  výnos nemění.
- Peněžně vážený výnos téměř prázdného výběru: číslo / pomlčka. Platí pomlčka u výběru
  vyprázdněného odchozími toky; míra ze zbytku roste s každým dalším dnem. Po propadu cen se ztráta
  ukáže.
- Aktivum bez ceny v časově váženém výnosu: vynechat každý den, kdy je drženo / jen den, kdy se
  s ním obchoduje, mění se jeho množství nebo dostane první cenu. Platí druhé; jedna mince bez ceny jinak zahodí výnos
  celého výběru.
- Cena dne v historii: po hodinách / závěrečná. Platí závěrečná; ukazatele se počítají po dnech.
- Cena dneška: včerejší závěrečná / průběžná. Platí průběžná.
- Přesun ve výnosech a v zisku za období: pořizovací cena / tržní cena dne. Platí tržní;
  pořizovací cena by v den přesunu vytvořila skok, který výnosem není, a zisk vydělaný před
  obdobím by přičetla do období.
- Daně v ukazatelích: odečítat / neodečítat. Platí neodečítat; daně počítá jen stránka Daně
  ([SDD-013](sdd-013-dane.md)).
- Pořizovací cena prodaných kusů: vážený průměr / FIFO. Platí vážený průměr; FIFO po účtech
  počítají jen Daně ([SDD-013](sdd-013-dane.md)).
- Kurz u kryptoměny: přes kotaci v dolarech / žádný. Platí žádný; krypto je samostatný díl, ne
  dolar.
- Části zisku podle měn: cena a kurz / cena, výnosy a poplatky a kurz. Platí tři části; výnosy
  a poplatky se v ceně ztrácejí.
- Zisk aktiva za období: nerealizovaný ke dni / změna za období. Platí změna za období; konec
  odpovídá dlaždici Zisk.

## Dopady

—
