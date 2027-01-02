# SDD-006 — Zdroje dat

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md), [004](sdd-004-evidence-investic.md),
  [005](sdd-005-ukazatele.md)

## Rozsah

Odkud přicházejí transakce, ceny a kurzy, jak se nahrávají a stahují a co se děje, když zdroj
selže. Co transakce znamená, patří [SDD-004](sdd-004-evidence-investic.md).

## Popis

### Přehled

| Zdroj | Způsob | Co dává |
| --- | --- | --- |
| Portu | soubor CSV za účet | transakce všech portfolií účtu |
| Trading 212 | API | transakce a pozice |
| Revolut | výpis krypto účtu | transakce |
| Trezor | blockchain podle veřejných adres, nebo export z Trezor Suite | transakce |
| AnyCoin | soubor CSV k účtu Trezor | částky zaplacené za nákupy poslané do Trezoru |
| Zaměstnanecké akcie | ruční zápis | přidělení a prodeje akcií |
| ČNB | API a soubor | kurzy a 2T repo sazba |
| ČSÚ | API | měsíční změna indexu spotřebitelských cen |
| Yahoo Finance | API | ceny akcií, fondů a kryptoměn |

### Nahrání souboru

Soubor se uloží celý, nebo vůbec. Řádek, kterému import nerozumí, nahrání odmítne a ukáže.
Opakované nahrání téhož nebo překrývajícího se období nic nezdvojí; soubor proto obsahuje celé
dny. Aplikace si drží řádky tak, jak přišly, a umí je zpracovat znovu.

### Portu

Portfolio vzniká podle názvu v souboru. Převod mezi portfolii je v souborech na obou stranách
a páruje se sám. Dividenda se eviduje po zdanění a nese hrubou dividendu ze souboru. Řádky nenesou čas.

Soubor, ve kterém chybí řádky účtu už uložené ze dnů mezi jeho prvním a posledním dnem, se uloží
až po potvrzení. Tak se ozve přejmenované portfolio i řádek, který Portu zapsalo jinak, protože by
se takové transakce počítaly dvakrát.

### Trading 212

Aplikace čte historii jednoho účtu: obchody, dividendy, vklady, výběry, úroky a poplatky. Klíč
k API zadává uživatel v Nastavení; stačí mu oprávnění ke čtení.

Každý Pie je portfolio a nese jeho název. Akcie koupená mimo Pies má vlastní portfolio pojmenované
názvem a tickerem akcie, například „Apple (AAPL)“. Portfolio Hotovost drží hotovost celého účtu.
Portfolio Pie nebo akcie drží jen cenné papíry: nákup do něj přesune peníze z portfolia Hotovost,
prodej a dividenda je přesunou zpět. Akcie, kterou portfolio Hotovost už drží, v něm zůstane.

Zdroj u obchodu Pie neuvádí. Aplikace ho určí podle složení Pies a podle obchodů provedených ve
stejnou chvíli. Dividenda se dělí mezi portfolia podle kusů držených v den výplaty; hrubá částka
je hrubá částka na kus krát kusy, v měně akcie, a dělí se stejně. Úprava srážkové daně je dividenda
s hrubou částkou nula. Je to vklad s neceloučíselnou částkou bez poplatku ve stejné minutě, který
není vyšší než dosud sražená a nevrácená daň z dividend účtu s rezervou 10 % na rozdíl kurzů;
vyšší takový vklad je vklad. Dříve uložená úprava vyšší než tato mez se do vrácené daně nepočítá.
Každou úpravu stažení uvede ve varování. Daň se porovnává v korunách kurzem ČNB; bez kurzu nebo hrubé
částky některé dividendy je vklad úpravou a varování to řekne. Dělení akcií
se zapíše každému portfoliu, které akcii drží. Obchod akcie, kterou drží Pie, u kterého Pie určit
nejde, připadne portfoliu akcie a stažení na něj upozorní. Přiřazení se později samo nemění.

Poplatek za převod měny u obchodu je poplatek nákupu nebo prodeje. Převod mezi účty Trading 212
je vklad nebo výběr. Titul, který chybí v seznamu nástrojů zdroje, je akcie; titul, který seznam vede
jinak než jako akcii nebo ETF, se neuloží. Obchody, které dřívější stažení
u takového titulu přeskočilo, se zapíšou spolu s jeho dalším obchodem, jakmile se titul ukládá.
Událost, kterou aplikace nezná, se neuloží a každé stažení na ni upozorní. Spin-off
(`SPIN_OFF`, `STOCK_DISTRIBUTION`, `CUSTOM_STOCK_DISTRIBUTION`) a fúzi (`STOCK_ACQUISITION`,
`CASH_AND_STOCK_ACQUISITION`) uživatel zapíše ručně (ES-0039); každá distribuce je jedna událost,
provedení akvizice jednoho dne jsou jedna fúze. Zapsaná událost už neupozorňuje. Držení se bere ke
dni před událostí, doplatek je v měně hotovosti provedení a za běžícího stažení zapsat nejde. Zůstatek se se zdrojem porovnává za každé portfolio. Akcie bez
cen se porovná až po prvním stažení cen, které ji zahrnulo, protože s cenami se stahuje i dělení
akcií. Nové dělení akcií nebo první ceny akcie spustí stažení Trading 212.

### Revolut

Každá mince má v účtu vlastní portfolio pojmenované podle mince. Účet nedrží hotovost: nákup je
vklad a nákup zároveň, prodej je prodej a výběr. Prodej a nákup ve stejný okamžik je výměna bez
vkladu a výběru: výnos prodeje se přesune do portfolia koupené mince a zaplatí nákup. Poplatek z nákupu
se strhává z připsaných mincí a je poplatkem nákupu; poplatek za odeslání se strhává z mincí navíc a je ztráta. Stake
a unstake množství nemění; odměna ze stakingu a odměna Learn jsou příjem bez vkladu, každá svého druhu. Odeslání je přesun ven.

Časy výpisu jsou pražské. Mince, kterou platforma přejmenovala, se vede pod novým názvem.

### Trezor

Každá mince má v účtu vlastní portfolio pojmenované podle mince; účty sítí se nerozlišují.

Uživatel zadá veřejné adresy; u Bitcoinu veřejný klíč účtu, ze kterého aplikace adresy odvodí.
Veřejný klíč aplikaci neopouští a v databázi je zašifrovaný šifrovacím klíčem nasazení; bez
něj zůstane nezašifrovaný a zašifruje se při prvním startu s klíčem. Bez klíče, kterým byl
zašifrován, se Bitcoin nečte, stažení to uvede v upozornění a nastavení ukáže klíč jako
nečitelný. Klíč zadaný znovu bez šifrovacího klíče nasazení se při startu s klíčem smaže a platí
zašifrovaná kopie. Čtou se sítě Bitcoin, Ethereum, BNB Smart Chain, Solana a XRP a tokeny, které
aplikace umí ocenit; token se pozná podle kontraktu, ne podle názvu. Čtou se jen potvrzené
transakce, u Solany včetně transakcí verze 1. Z přesunu mezi vlastními adresami je ztrátou jen jeho poplatek. Výměna v peněžence je
výměna aktiva: získaná mince převezme pořizovací cenu odevzdané.

Ethereum a BNB Smart Chain se čtou přes službu s klíčem, který uživatel zadává v Nastavení. Bez
klíče se tyto sítě nečtou.

Síť, kterou se nepodaří přečíst, je varování stažení; ostatní sítě se uloží a příští stažení
pokračuje tam, kde skončilo. Zůstatek se s blockchainem porovnává za každou minci.

Export z Trezor Suite je soubor za účet sítě; nahrát jich jde víc najednou. Nese stejné
identifikátory transakcí jako blockchain; oba zdroje se doplňují a nic nezdvojí. Řádek jiné než
přijaté transakce, který míří na vlastní adresu účtu, je příchod. Neúspěšná transakce je jen
poplatek. Odchod jedné mince a příchod jiné v téže transakci je výměna. Z tokenů se z exportu
eviduje jen ten, který aplikace umí ocenit; ostatní výsledek nahrání vyjmenuje.

Export AnyCoinu se nahrává k účtu Trezor. Příchody do peněženky se berou popořadě; příchod se
spáruje s nákupem téže mince ze stejného nebo dřívějšího dne, jehož množství je stejné nebo
nejvýš o 5 % větší, když je takový nákup jediný. Spárovaný příchod je vklad v zaplacené částce
ke dni příchodu a poplatek za odeslání je součástí pořizovací ceny. Nákup, který na příchod
čeká, v evidenci není.

### Zaměstnanecké akcie

Uživatel určí akcii účtu jejím symbolem u Yahoo Finance; aplikace mu ho pomůže najít podle
názvu firmy. Akcii aplikace před založením účtu ověří u Yahoo: musí to být akcie s denními
cenami, obchodovaná v korunách, eurech nebo dolarech. Akcii, kterou už eviduje z jiného zdroje,
použije znovu. Účet má jedno portfolio pojmenované symbolem akcie a nedrží hotovost. Uživatel
zapisuje přidělení (den a celý počet kusů) a prodej (den, počet kusů, který smí být zlomek, cena za
kus a poplatek v měně akcie). Prodej je
prodej a výběr čistého výnosu zároveň. Zápis nesmí v žádný den dostat držené kusy pod nulu.
Dělení akcií ze zdroje cen, i dřívější, se samo zapíše do portfolia, které akcii v jeho den drží;
kusy zapsané před ním jsou v počtu před dělením. Pořizovací cena celku se nemění, cena za kus se
přepočte. Stažení cen, které dělení zapsalo, na to upozorní: kusy zapsané už v počtech po dělení je
třeba opravit. Dělení, po kterém by některý zapsaný prodej neměl dost kusů, se nezapíše a stažení cen na
to upozorní; zápis ani smazání pak nesmí chybějící kusy zvětšit.
Oprava zápisu je jeho smazání a nový zápis.

### Ceny a kurzy

Aktivum nese symbol, pod kterým ho zdroj cen zná; kde ho zdroj transakcí neuvádí, najde ho
aplikace podle ISIN a měny. Kde zdroj aktivum nevede nebo mu část historie chybí, platí cena
z vlastních nákupů a prodejů, mezi nimi poslední známá. Kryptoměna, jejíž symbol u zdroje cen
aplikace nezná, zdroj ceny nemá.

Kurzy měn se stahují od 1. ledna roku první transakce v měně
([SDD-013](sdd-013-dane.md)).

Ceny benchmarků Srovnání ([SDD-011](sdd-011-srovnani.md)), repo sazba a inflace se stahují
spolu s cenami a kurzy, od první transakce evidence, a nejsou v žádném portfoliu. Ceny
benchmarků musí přijít v eurech; jinou měnu stažení neuloží a upozorní na ni.

Název aktiva přichází se stahováním cen od zdroje cen; u kryptoměny bez měny kotace. Měna má
název pevný. Aktivum bez názvu ukazuje místo něj symbol.

### Stahování

Aplikace stahuje sama, každý zdroj nejméně jednou denně, a po výpadku dožene chybějící dny.
Ceny dneška obnovuje nejméně jednou za hodinu. Ve více instancích stahuje vždy jen jedna.
Stažení jde spustit i ručně; ruční stažení Trading 212 a peněženek stáhne jen data uživatele, který
ho spustil, a probíhající stažení vidí jen jeho uživatel.

Každé stažení a nahrání zanechá záznam: zdroj, čas, výsledek, počet nových transakcí a chybu.
Selhané stažení nese i stavový kód HTTP, když ho zdroj vrátil.
Po stažení se dopočtený stav porovná se zůstatkem, který hlásí zdroj; rozdíl je varování.
Přehled u každého portfolia ukáže den, ke kterému má data.

### Klíče zdrojů

Každý uživatel má vlastní klíč Trading 212 a vlastní klíč služby pro Ethereum a BNB Smart Chain;
stahování na pozadí běží pro každého uživatele s jeho klíči. Klíče jsou v databázi zašifrované
šifrovacím klíčem nasazení. Aplikace uložený klíč nikdy nevrací; rozhraní ukáže jen to, že je nastaven, a poslední
tři znaky klíče API. Klíč se před uložením ověří u služby. Bez šifrovacího klíče nasazení klíč
uložit nejde a zdroj se nestahuje. Z proměnných prostředí se klíče zdrojů nečtou.

## Rozhodnutí

- Portu a Revolut: napodobit přihlášení uživatele / nahrát export. Platí export.
- Trezor: číst jen zůstatky / číst transakce. Platí transakce; z nich jde poznat vklad, přesun
  i odměna.
- Ceny akcií a fondů: placená služba / Yahoo Finance. Platí Yahoo Finance.
- Ceny kryptoměn: Binance / Yahoo Finance. Platí Yahoo Finance; ceny mají jeden zdroj.
- Prodej a nákup kryptoměny ve stejný okamžik: prodej a nákup / výměna. Platí výměna; vkladem
  a výběrem jsou jen peníze z banky a do banky.
- Chybný soubor: uložit, co jde / odmítnout celý. Platí odmítnout celý.
- Plánování: knihovna pro úlohy na pozadí / vlastní služba v aplikaci. Platí vlastní služba.
- Pies v Trading 212: jedno portfolio za účet / portfolio za Pie. Platí portfolio za Pie.
- Revolut: jedno portfolio za účet / portfolio za minci. Platí portfolio za minci.
- Trezor: portfolio za účet sítě / portfolio za minci. Platí portfolio za minci.
- Bitcoin v Trezoru: jednotlivé adresy / veřejný klíč účtu. Platí veřejný klíč; nové adresy
  najde aplikace sama.
- Tokeny v Trezoru: kontrakt zadá uživatel / kontrakty zná aplikace. Platí aplikace; token bez
  zdroje ceny hodnotu nemá.
- Ethereum a BNB Smart Chain: jen export / služba s klíčem. Platí služba s klíčem; historii těchto
  sítí bez klíče žádný zdroj nedává.
- Nákup z AnyCoinu: vlastní účet, na kterém mince čeká / vklad ke dni příchodu do peněženky.
  Platí vklad ke dni příchodu.
- Hotovost v Pie: v portfoliu Pie / v portfoliu Hotovost. Platí Hotovost; pohyby hotovosti
  mezi účtem a Pie zdroj nevrací.
- Akcie mimo Pies: v portfoliu Hotovost / jedno portfolio všech akcií / portfolio každé akcie.
  Platí portfolio každé akcie; portfolio je to, co uživatel kupuje.
- Neznámá událost při stažení: zastavit stažení / upozornit a pokračovat. Platí upozornit.
- Klíče zdrojů: tajemství nasazení / v databázi zašifrované. Platí databáze; klíč se mění bez
  nového nasazení a v nasazení zůstává jen šifrovací klíč.

## Dopady

- [SDD-012](sdd-012-prijmy.md): Příjmy berou hrubou částku dividendy a odměny ze stakingu.
- [SDD-011](sdd-011-srovnani.md): benchmarky Srovnání berou ceny, repo sazbu a inflaci ze stahování.
- [SDD-001](sdd-001-architektura.md): stahování běží v procesu aplikace a ve více instancích se
  o něj dělí přes databázi; šifrovací klíč klíčů zdrojů je tajemství z proměnné prostředí.
