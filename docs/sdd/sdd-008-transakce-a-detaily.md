# SDD-008 — Transakce a detaily

- **Stav:** platí
- **Související SDD:** [004](sdd-004-evidence-investic.md), [005](sdd-005-ukazatele.md),
  [007](sdd-007-prehled-a-import.md)

## Rozsah

Co ukazují stránka Transakce, detail aktiva, detail portfolia a detail štítku a jak se na ně
přichází. Výběr, období, graf, dlaždice a tabulky, které sdílejí s Přehledem, patří
[SDD-007](sdd-007-prehled-a-import.md), ukazatele [SDD-005](sdd-005-ukazatele.md).

## Popis

### Transakce: výběr a období

Stránka Transakce má výběr a období jako Přehled a sdílí s ním adresu: přechod mezi nimi výběr
i období zachová. Seznam je jen ke čtení.

### Transakce: součty

Nad seznamem jsou součty výběru za období: Nakoupeno s počtem nákupů, Prodáno s realizovaným
ziskem, Vklady, Výběry, Příjmy a odměny (dividendy, navrácení kapitálu, úroky a všechny odměny) a Poplatky a daně.
Vklady a Výběry jsou vše, co do výběru přišlo zvenku nebo z něj odešlo ven, i kryptoměny
a přidělené akcie; přesuny mezi portfolii mezi ně nepatří. Každý součet má nápovědu s definicí.

### Transakce: filtry

Filtr druhu má volby Vše, Nákupy, Prodeje, Vklady, Výběry, Příjmy a odměny, Poplatky a daně, Přesuny
a Ostatní, každou s počtem transakcí. Zaškrtnout jde víc voleb najednou; Vše filtr zruší.
Hledání prochází symbol a název aktiva, portfolio, účet, platformu a poznámku a nerozlišuje
velká a malá písmena ani háčky a čárky. Pole Aktivum zúží seznam na jedno aktivum výběru.
Vypínač Seskupit po dnech spojí transakce stejného dne, druhu, aktiva a portfolia do jednoho
řádku. Filtry jsou součástí adresy.

### Transakce: seznam

Seznam je od nejnovější transakce, rozdělený po měsících. Měsíc nese počet transakcí a součty
nákupů, prodejů, vkladů a výběrů. Řádek ukazuje den, druh, aktivum se symbolem a názvem,
portfolio s účtem, kusy, cenu za kus a částku v korunách. Pod cenou je cena v původní měně, pod
částkou poplatek nákupu, realizovaný zisk prodeje nebo částka dividendy v původní měně. Seznam
ukazuje 50 transakcí a Načíst další přidá dalších 50.

Spárovaný přesun je jeden řádek, zdrojové portfolio → cílové portfolio. Spárovaný nákup
z AnyCoinu je nákup. Odchod jedné mince spojený s příchodem jiné je výměna. Nespárovaný příchod
je vklad a odchod výběr. Podvodné příchody a přesuny hotovosti, které platforma dělá sama
u obchodu (mezi Pie a účtem Trading 212, při směně mincí v Revolutu), seznam neukazuje.

Aktivum v řádku je odkaz na detail aktiva, kromě hotovosti, portfolio odkaz na detail portfolia.

Na mobilu je řádek karta: druh a aktivum, portfolio, kusy a cena a vpravo částka.

### Detail aktiva

Detail ukazuje aktivum ve výběru a období, se kterými uživatel přišel. Nad nadpisem je cesta
Přehled › Aktiva › název; nadpis je název aktiva, i na mobilu, pod ním symbol, druh a počet portfolií.

Graf má pohledy Cena, Hodnota a Zisk. Cena je cena kusu v korunách s čárkovanou čarou
průměrné nákupní ceny a se značkami nákupů ▲ a prodejů ▼ na čáře ceny; pod grafem je pás
držených kusů. Značka pod ukazatelem nebo prstem ukáže den, portfolio, kusy, cenu, částku a
u prodeje realizovaný zisk. Hodnota je hodnota držených kusů, Zisk je zisk aktiva od
začátku období. Velké číslo ukazuje v Ceně cenu ke dni a změnu ceny za období, v Hodnotě
hodnotu a kusy, v Zisku zisk za období a výnosy. Tažením myší v grafu se přiblíží úsek dní jako na
Přehledu, i s tlačítkem Zpět.

Dlaždice: Kusy, Hodnota s podílem na výběru, Průměrná nákupní cena s pořizovací cenou,
Nerealizovaný zisk v korunách a procentech, Realizovaný zisk za období s počtem prodejů a Zisk
celkem za období, menším písmem od začátku. Tabulka Kde je má řádek za každé portfolio výběru,
které aktivum drží nebo v období prodalo: kusy, průměrná nákupní cena, hodnota, nerealizovaný
zisk v korunách a v procentech a realizovaný zisk. Pod ní je seznam transakcí aktiva s filtry druhu a odkazem Všechny
v Transakcích.

### Detail portfolia

Nad nadpisem je cesta Přehled › platforma › účet › portfolio; platforma a účet otevřou Přehled
s jejich portfolii. Pod nadpisem je platforma, účet a den dat. Graf, dlaždice a varování jsou
jako na Přehledu pro samotné portfolio. Pod nimi je tabulka Aktiva portfolia a seznam transakcí
portfolia.

### Detail štítku

Nad nadpisem je cesta Přehled › Štítky › štítek; pod nadpisem počet portfolií a nejstarší den
dat jejich účtů. Graf, dlaždice a varování jsou jako na Přehledu pro
portfolia štítku. Pod nimi je tabulka Portfolia štítku s odkazem Upravit štítek do Nastavení,
tabulka Aktiva sloučená přes portfolia
štítku a seznam transakcí štítku. Detail má i Bez štítku.

### Cesty

Na detail se přichází z řádků tabulek Přehledu, z řádků Rozložení na Alokaci
([SDD-010](sdd-010-alokace.md)), z odkazů v seznamech transakcí a z jiného detailu. Celý řádek
tabulky je odkaz se šipkou na konci. Každá část cesty
nad nadpisem je odkaz; Přehled se otevře se stejným výběrem a obdobím, Aktiva s tabulkou Aktiva.
Období detailu je součástí adresy a cesta zpět ho přenese. Tlačítko zpět vede na stránku, ze
které uživatel přišel, se stejným výběrem a obdobím, a nese její název, například Zpět na
Alokaci; detail otevřený přímo z adresy vede zpět na Přehled. Na mobilu je nad nadpisem jen odkaz
zpět na předchozí část cesty.

Seznamy, grafy a dlaždice zůstávají po změně filtru nebo období zešedlé, dokud nedorazí nový
obsah. Částky skrývá soukromý režim.

## Rozhodnutí

- Seznam transakcí: stránkovat / načítat další. Platí načítat další; seznam drží měsíce pohromadě.
- Spárovaný přesun: dva řádky / jeden řádek. Platí jeden; jde o jednu událost.
- Technické přesuny hotovosti platformy: ukázat / skrýt. Platí skrýt; každý obchod v Pie by měl
  navíc řádek.
- Úprava transakce v seznamu: ano / jen čtení. Platí jen čtení.
- Detail aktiva: celá historie / výběr z Přehledu. Platí výběr; detail odpovídá řádku, ze
  kterého uživatel přišel.

## Dopady

- [SDD-005](sdd-005-ukazatele.md): ukazatele aktiva, které detail aktiva a tabulka Aktiva ukazují.
- [SDD-007](sdd-007-prehled-a-import.md): navigace a řádky tabulek Přehledu vedou sem.
- [SDD-010](sdd-010-alokace.md): řádky Rozložení vedou sem.
