# SDD-004 — Evidence investic

- **Stav:** platí
- **Související SDD:** [005](sdd-005-ukazatele.md), [006](sdd-006-zdroje-dat.md)

## Rozsah

Co aplikace o investicích eviduje: členění, aktiva, transakce a přesuny, a jak z nich vzniká
stav ke dni. Výpočet hodnoty a výnosů patří [SDD-005](sdd-005-ukazatele.md), původ dat
[SDD-006](sdd-006-zdroje-dat.md).

## Popis

### Členění

Investice se člení na platformu, účet a portfolio. Platforma je místo, kde investice leží: Portu,
Trading 212, Revolut, Trezor a zaměstnanecké akcie. Účet je účet u platformy. Portfolio je
nejmenší celek s vlastními pozicemi a vlastní hotovostí; každá transakce patří právě jednomu.

Platformy zná aplikace předem. Účty zakládá uživatel, import nebo stažení. Portfolio vzniká
s prvními daty, která do něj patří.

Zobrazení vynechává úroveň, která nic nerozlišuje. Platforma s jediným účtem účet nejmenuje:
jinde se píše Platforma · účet, tady jen platforma. Účet s jediným portfoliem se ukazuje jako
jeden řádek s názvem účtu a portfolio se nejmenuje. Počítá se každý účet platformy, i bez
portfolia. Hledání najde i nejmenovaný účet a portfolio.

Portfolio pojmenované symbolem mince se zobrazuje s názvem mince, například Bitcoin (BTC).
Mince, jejíž název zdroj ceny nedal, se zobrazuje jen symbolem.

### Aktiva

Aktivum je akcie, fond, kryptoměna nebo měna. Hotovost je aktivum v dané měně a portfolio jí
může držet víc měn najednou. Aktivum má symbol, název, měnu, ve které se oceňuje, a zdroj ceny.
Akcie a fond z Trading 212 se zobrazují symbolem burzy, který Trading 212 uvádí; bez něj
vlastním kódem nástroje.

Stejné aktivum z různých zdrojů je jedno aktivum pro zobrazení: akcie a fond podle ISIN,
kryptoměna a měna podle symbolu, akcie a fond bez ISIN podle druhu a symbolu.

### Transakce

Transakce je jedna událost v jednom portfoliu. Mění množství jednoho nebo více aktiv; nákup
ubere hotovost a přidá kusy. Druhy: vklad, výběr, nákup, prodej, směna měny, výměna aktiva,
dividenda, navrácení kapitálu, úrok, odměna ze stakingu, odměna, poplatek, daň, přesun ven, přesun dovnitř,
přidělení akcií, dělení akcií a oprava. Dělení akcií mění jen počet kusů aktiva.

Fúze a spin-off jsou dělení s událostí, kterou zapisuje uživatel (ES-0039). Fúze odepíše kusy
zaniklého titulu, připíše kusy nového a přenese na něj celou pořizovací cenu odepsaných kusů; doplatek
v hotovosti přibude portfoliu hotovosti. Spin-off připíše kusy nového titulu a přenese na něj
zadaný podíl pořizovací ceny původního. Zisk, vklady ani vložená částka se událostí nemění. Kusy
a doplatek se mezi portfolia držící původní titul dělí poměrem držených kusů.

Nákup nese poplatek, který za něj platforma strhla, pokud ho zdroj uvádí. Dividenda a navrácení
kapitálu nesou aktivum, ze kterého plynou. Dividenda nese hrubou částku před srážkovou daní a její
měnu, pokud ji zdroj uvádí.

Transakce patří dni podle pražského času; obě strany přesunu patří dni té dřívější. Stav se
vyhodnocuje ke konci dne; pořadí transakcí uvnitř dne ho nemění. Transakce vzniká importem, stažením
nebo ručním zápisem.

### Vklad a výběr

Vklad je majetek, který do portfolia přišel zvenčí: peníze z bankovního účtu, kryptoměna koupená
za peníze mimo evidenci a přidělené zaměstnanecké akcie. Výběr je majetek, který z evidence
odešel. Dividenda, úrok a odměny vklad nejsou.

Vklad a výběr v jiné podobě než v korunách se oceňují cenou a kurzem svého dne; kde zdroj uvádí
zaplacenou částku, platí ta.

### Přesun

Přesun mezi vlastními portfolii jsou dvě transakce, odchod a příchod, které k sobě patří.
S přesunem se přenáší pořizovací cena. Poplatek sítě je ztráta.

Kde zdroj jmenuje obě strany, spáruje je aplikace sama. Jinde je spáruje, když sedí aktivum
i množství, dny se liší nejvýš o jeden a jiná dvojice možná není. Nespárovaný odchod se počítá
jako výběr a nespárovaný příchod jako vklad; přehled na ně upozorní, dokud je uživatel
nepotvrdí jako vklad nebo výběr.

Odchod jedné kryptoměny a příchod jiné spojí uživatel jako výměnu. Získaná mince převezme
pořizovací cenu odevzdané.

### Podvodné transakce

Příchod kryptoměny bez protistrany, jehož hodnota dne je pod 1 Kč, se eviduje, aby seděl
zůstatek, ale je skrytý, není vkladem a přehled na něj neupozorní. Token, který aplikace nezná
a uživatel nezadal, se neeviduje vůbec.

### Zaměstnanecké akcie

Účet zaměstnaneckých akcií drží akcie jedné firmy, které uživatel určí při jeho založení
a které se pak nemění. Přidělení akcií zapisuje uživatel ručně: den a počet kusů. Přidělení je
vklad akcií v ceně dne. Granty, jejich rozvrh a budoucí přidělení aplikace neeviduje. Účet nese
pro každý rok zdanění přidělení ([SDD-013](sdd-013-dane.md)).

### Stav

Evidence drží jen transakce a ceny. Množství, hodnota a každý ukazatel se z nich počítají při
dotazu; nic odvozeného se neukládá. Oprava staré transakce nebo ceny se proto projeví v celé
historii.

Historie portfolia sahá k jeho první transakci.

## Rozhodnutí

- Odvozený stav: ukládat denní stavy / počítat při dotazu. Platí počítat; pravda je jedna.
- Hotovost: mimo evidenci / aktivum. Platí aktivum; zisk portfolia tak obsahuje dividendy,
  poplatky i neinvestovaný zůstatek.
- Detail: jen součty za portfolio / každé aktivum. Platí každé aktivum.
- Přesun: jedna transakce přes dvě portfolia / dvě spárované transakce. Platí dvě; každá strana
  přichází z jiného zdroje a v jiný čas.
- Cena přesunu: tržní cena dne / pořizovací cena. Platí pořizovací; cílové portfolio ukazuje
  zisk od nákupu.
- Zaměstnanecké akcie: vloženo nic / hodnota v den přidělení. Platí hodnota v den přidělení.
- Přidělení zaměstnaneckých akcií: dopočítat z grantu / zapsat ručně. Platí ručně; granty se
  neevidují.
- Podvodné příchody: neevidovat / evidovat skrytě. Platí skrytě; zůstatek sedí se zdrojem.
- Párování přesunu mezi účty: navrhnout a nechat potvrdit / spárovat samo. Platí samo, když je
  dvojice jediná možná; zbylý přesun potvrdí uživatel jako vklad, výběr nebo výměnu.

- Sloučení aktiv: nikdy / podle ISIN a symbolu. Platí podle ISIN a symbolu; tentýž fond u dvou
  platforem je jeden řádek.

## Dopady

—
