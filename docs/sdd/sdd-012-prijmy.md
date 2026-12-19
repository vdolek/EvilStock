# SDD-012 — Příjmy

- **Stav:** platí
- **Související SDD:** [004](sdd-004-evidence-investic.md), [005](sdd-005-ukazatele.md),
  [006](sdd-006-zdroje-dat.md), [007](sdd-007-prehled-a-import.md), [008](sdd-008-transakce-a-detaily.md)

## Rozsah

Co stránka Příjmy počítá a ukazuje: dividendy, úroky a odměny ze stakingu výběru po měsících
a letech, jejich průměr, výnosnost a odhad na 12 měsíců. Výběr portfolií a štítků a období patří
[SDD-007](sdd-007-prehled-a-import.md), hodnota výběru a pořizovací cena aktiva
[SDD-005](sdd-005-ukazatele.md), hrubá částka dividendy ze zdrojů [SDD-006](sdd-006-zdroje-dat.md).

## Popis

### Výběr a období

Příjmy jsou podstránka Analýz. Mají výběr Štítky a Portfolia, období a odkaz na výběr jako
Přehled a sdílejí s ním výběr a období v adrese. Období začíná nejdřív první transakcí výběru.

### Příjem

Příjem je výplata do vybraného portfolia:

| Druh | Transakce | Částka |
| --- | --- | --- |
| Dividendy | dividenda, i úprava srážkové daně | po srážkové dani, kurzem ČNB dne výplaty |
| Úroky | úrok | kurzem ČNB dne výplaty |
| Staking | odměna ze stakingu | kusy krát cena mince dne připsání |

Navrácení kapitálu a ostatní odměny příjem nejsou. Odměna ze stakingu bez ceny dne má hodnotu nula
a stránka na ni upozorní. Dividenda vyplacená v kusech se ocení cenou dne.

### Srážková daň

Sražená daň výplaty je hrubá částka v korunách minus čistá částka v korunách, obojí kurzem dne
výplaty. Výplata bez hrubé částky má daň nula. Kde je hrubá částka v jiné měně než výplata,
rozdíl do 1 % hrubé částky a záporný rozdíl jsou kurzový rozdíl a daň je nula. Úprava srážkové
daně má hrubou částku nula, takže sraženou daň sníží o vrácenou částku.

### Měsíce a roky

Měsíce jsou kalendářní; první a poslední ořízne období. Průměrný měsíc období je příjem období
dělený počtem měsíců, kde částečný měsíc se počítá poměrem dnů. Průměr 12 měsíců u měsíce je
součet příjmů tohoto a 11 předchozích celých měsíců dělený dvanácti; měsíc, který ke konci období
neskončil, ani měsíc, před kterým výběr 11 měsíců neexistoval, průměr nemá. Rok je součet svých
měsíců.

### Ukazatele

| Ukazatel | Definice |
| --- | --- |
| Za období | Příjem období a sražená daň období. |
| Průměr měsíčně | Příjem období dělený počtem měsíců období. |
| Posledních 12 měsíců | Příjem 12 měsíců končících posledním dnem období; meziroční změna proti 12 měsícům před nimi. |
| Výnosnost | Příjem posledních 12 měsíců dělený průměrnou denní hodnotou výběru za stejnou dobu. |
| Odhad na 12 měsíců | Součet odhadu 12 kalendářních měsíců po měsíci dneška. |

Výnosnost u výběru mladšího než 12 měsíců a meziroční změna u výběru mladšího než 24 měsíců
nejsou.

### Odhad

Odhad je jen u období, které končí dnes. Dividenda každé výplaty posledních 12 měsíců dá čistou
částku na kus držený na konci dne výplaty krát kusy držené dnes, do měsíce se stejným číslem
příštího roku; dělení akcií mezi výplatou a dneškem kusy výplaty přepočte. Úroky každého měsíce
jsou úroky posledního celého měsíce, staking průměr tří posledních celých měsíců. Odhad nepočítá
s budoucími nákupy, prodeji ani změnou sazeb a kurzů.

### Stránka

Pod hlavičkou je pět dlaždic ukazatelů; Posledních 12 měsíců, Výnosnost a Odhad mají nápovědu
s definicí. Bez odhadu dlaždice i sloupec odhadu zůstanou a ukážou pomlčku.

Karta grafu má přepínač Měsíce a Roky. Měsíce jsou skládané sloupce Dividendy, Úroky a Staking
s čarou průměru 12 měsíců; za svislou čarou „odhad“ stojí šrafované sloupce odhadu. Popisek
měsíce ukáže druhy, celkem, sraženou daň a průměr. Roky mají sloupec za kalendářní rok a nad ním
součet a změnu proti předchozímu roku; běžící rok je skutečnost a šrafovaný odhad zbylých
měsíců, další rok šrafovaný odhad. Kde se sloupce nevejdou, graf ukáže poslední a starší jsou
posunem do strany.

Tabulka Po aktivech má řádek za druh a aktivum přes vybraná portfolia; úrok má řádek za měnu
a úprava srážkové daně řádek Bez aktiva. Sloupce: Aktivum s platformou a portfoliem, Druh, Dny
výplat (dny, kdy přišla výplata), Srážková daň, Čistě, Podíl, Poslední výplata, Výnos z nákupu
(příjem posledních 12 měsíců dělený pořizovací cenou držených kusů) a Odhad 12 m. Filtr Vše, Dividendy, Úroky
a Staking; řádek Celkem sčítá zobrazené řádky. Řádek dividendy a stakingu vede na detail aktiva.
Pod tabulkou je věta o zdrojích částek.

### Barvy

Dividendy mají první barvu kategorické palety dílů, Úroky třetí a Staking čtvrtou. Čára průměru
má barvu textu.

### Mobil

Dlaždice jsou dvě vedle sebe a Výnosnost je v dlaždici Posledních 12 měsíců. Graf po měsících
ukáže posledních 24 měsíců a odhad, starší posuvníkem; částky nad sloupci let se na úzkém grafu
zkrátí nebo skryjí a zůstanou v popisku sloupce. Přepínače jsou přes
celou šířku. Řádek tabulky je karta: aktivum, čistě, podíl, druh, dny výplat a daň. Částky skrývá
soukromý režim.

## Rozhodnutí

- Umístění: záložka grafu Přehledu / vlastní stránka. Platí vlastní stránka v Analýzách.
- Navrácení kapitálu: příjem / není příjem. Platí není; vrací vložené peníze.
- Odměny Revolut: staking i Learn / jen staking. Platí jen staking.
- Daň: ukládat sraženou daň / ukládat hrubou částku. Platí hrubá částka v její měně; Trading 212
  sraženou daň neuvádí.
- Trend: klouzavý průměr 12 měsíců / lineární regrese. Platí klouzavý průměr.
- Stejné aktivum ve více portfoliích: řádek za portfolio / jeden řádek. Platí jeden řádek.

## Dopady

- [SDD-004](sdd-004-evidence-investic.md): druh odměna ze stakingu, hrubá částka dividendy.
- [SDD-006](sdd-006-zdroje-dat.md): Portu a Trading 212 dávají hrubou částku dividendy, Revolut
  odlišuje staking.
- [SDD-007](sdd-007-prehled-a-import.md): Příjmy jsou podstránka Analýz a sdílejí výběr a období.
- [SDD-008](sdd-008-transakce-a-detaily.md): součet Výnosy na Transakcích dál nese navrácení
  kapitálu a všechny odměny.
