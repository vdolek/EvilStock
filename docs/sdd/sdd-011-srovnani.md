# SDD-011 — Srovnání

- **Stav:** platí
- **Související SDD:** [005](sdd-005-ukazatele.md), [006](sdd-006-zdroje-dat.md),
  [007](sdd-007-prehled-a-import.md), [010](sdd-010-alokace.md)

## Rozsah

Jak stránka Srovnání porovnává výnos a hodnotu výběru s benchmarky a co ukazuje. Výběr portfolií
a štítků a období patří [SDD-007](sdd-007-prehled-a-import.md), hodnota, toky a oba výnosy výběru
[SDD-005](sdd-005-ukazatele.md), stahování cen benchmarků [SDD-006](sdd-006-zdroje-dat.md).

## Popis

### Výběr a období

Srovnání je podstránka Analýz. Má výběr Štítky a Portfolia, období a odkaz na výběr jako Přehled
a sdílí s ním výběr a období v adrese. Srovnání začíná nejdřív první transakcí výběru. Zvolené
benchmarky jsou součástí adresy.

### Benchmarky

| Benchmark | Řada | Zdroj |
| --- | --- | --- |
| S&P 500 | iShares Core S&P 500 UCITS ETF (Acc), SXR8, v eurech | Yahoo Finance |
| MSCI World | iShares Core MSCI World UCITS ETF (Acc), IWDA, v eurech | Yahoo Finance |
| MSCI ACWI | iShares MSCI ACWI UCITS ETF (Acc), IUSQ, v eurech | Yahoo Finance |
| Nasdaq 100 | iShares Nasdaq 100 UCITS ETF (Acc), SXRV, v eurech | Yahoo Finance |
| Bitcoin | Bitcoin v eurech | Yahoo Finance |
| Inflace ČR | měsíční změna indexu spotřebitelských cen | ČSÚ |
| Spořicí účet | 2T repo sazba | ČNB |

Benchmark je denní úroveň v korunách. Cena ETF a Bitcoinu se přepočte kurzem ČNB dne, takže
výnos benchmarku nese i pohyb kurzu koruny jako výnos výběru. Inflace řetězí měsíční změny
indexu; uvnitř měsíce roste rovnoměrně v poměru dnů a po posledním zveřejněném měsíci stojí.
Měsíc, uprostřed kterého období končí, se do něj počítá, je-li zveřejněný.
Spořicí účet se úročí každý kalendářní den sazbou platnou ten den dělenou 365, bez daně. Den bez
hodnoty má poslední známou. Benchmark, který na začátku období hodnotu nemá, srovnání nemá
a stránka ukáže den, od kterého data má.

Naráz jdou zvolit nejvýš 3 benchmarky. Bez volby v adrese platí S&P 500 a MSCI World.

### Výnos

Výnos benchmarku za období je jeho úroveň na konci období dělená úrovní v den před prvním dnem
období, minus jedna. U období delšího než rok je i roční. Rozdíl výnosu je časově vážený výnos
výběru minus výnos benchmarku v procentních bodech, u období delšího než rok i z ročních hodnot.

### Stínové portfolio

Stínové portfolio dostane na začátku období hodnotu výběru a každý den jeho příchozí a odchozí
toky, jak je bere časově vážený výnos: vklady, přidělení akcií, výběry i přesuny přes hranici
výběru v tržní ceně dne. Za tok koupí nebo prodá benchmark za úroveň konce dne. Hodnota
stínového portfolia může klesnout pod nulu. Jeho peněžně vážený výnos se počítá ze stejných
toků, každý od konce svého dne, kdy za něj portfolio obchoduje. Nemá hodnotu, když stínové portfolio vyprázdnily odchozí toky,
podle stejného pravidla jako u výběru ([SDD-005](sdd-005-ukazatele.md)). Rozdíl hodnoty je hodnota výběru minus hodnota stínového portfolia ke konci
období. Vloženo je hodnota výběru na začátku období plus toky období.

### Stránka

Drží-li výběr v některém dni období aktivum bez ceny, stojí nahoře upozornění s jejich symboly:
jejich hodnota je 0 Kč a časově vážený výnos vynechá dny podle [SDD-005](sdd-005-ukazatele.md).

Pod hlavičkou je řádek čipů benchmarků v jejich barvách s poznámkou „nejvýš 3 naráz“; při třech
zvolených zbylé čipy zvolit nejde. Karta Srovnání za období má řádek Výběr a pod ním zvolené
benchmarky seřazené sestupně podle výnosu, benchmark bez srovnání poslední. Sloupce: výnos za
období, ročně, rozdíl výnosu (u období do roku za období), hodnota výběru nebo stínového
portfolia, peněžně vážený výnos a rozdíl hodnoty. Rozdíl výnosu, stínové portfolio, peněžně
vážený výnos a rozdíl hodnoty mají nápovědu s definicí.

Graf Časově vážený výnos ukazuje výběr plnou čarou a benchmarky čárkovaně v jejich barvách. Graf
Stínové portfolio ukazuje hodnotu výběru plochou, stínová portfolia čárkovaně a Vloženo tečkovaně.
Ukazatel nad dnem ukáže hodnoty všech čar. Karta Po letech má za každý kalendářní rok období časově
vážený výnos výběru a u každého benchmarku jeho výnos a rozdíl; první a poslední rok ořízne
období. Pod kartami je řádek se zdrojem každého zvoleného benchmarku.

### Barvy

Benchmarky mají pevné barvy z kategorické palety dílů: S&P 500 první, MSCI World třetí, MSCI ACWI
šestou, Nasdaq 100 druhou, Bitcoin čtvrtou, Inflace ČR osmou a Spořicí účet pátou. Výběr má
barvu hodnoty; sedmá barva se nepoužije, protože se jí podobá.

### Mobil

Výběr je tlačítko nad obdobím, čipy jsou řádek, který se posouvá do strany. Srovnání za období
je karta za řádek: název, roční výnos, rozdíl výnosu a rozdíl hodnoty, na druhém řádku menším
písmem výnos za období, hodnota a peněžně vážený výnos. Grafy jsou v jedné kartě s přepínačem
Výnos a Stínové portfolio. Po letech je blok za rok s řádkem za benchmark. Částky skrývá soukromý
režim.

## Rozhodnutí

- Benchmark akcií: cenový index / akumulační ETF. Platí akumulační ETF; nese dividendy
  i poplatky a dá se koupit.
- Měna srovnání: měna benchmarku / koruny. Platí koruny včetně pohybu kurzu.
- Počet benchmarků: jeden / nejvýš tři. Platí nejvýš tři s tabulkou nad grafy.
- Výchozí benchmarky: nastavení / napevno S&P 500 a MSCI World. Platí napevno.
- Spořicí účet: sazby bank / 2T repo sazba ČNB. Platí repo sazba; je oficiální, souvislá
  a nejlepší spořicí účty se jí drží blízko.
- Vloženo: investovaná částka Přehledu / začátek období plus toky v tržní ceně. Platí začátek
  období plus toky; tolik dostal výběr i stínové portfolio.

## Dopady

- [SDD-005](sdd-005-ukazatele.md): stínové portfolio bere toky a peněžně vážený výnos výběru.
- [SDD-006](sdd-006-zdroje-dat.md): ceny benchmarků, repo sazba a inflace se stahují s cenami.
- [SDD-007](sdd-007-prehled-a-import.md): Srovnání je podstránka Analýz a sdílí výběr a období.
- [SDD-010](sdd-010-alokace.md): benchmarky berou barvy z palety dílů.
