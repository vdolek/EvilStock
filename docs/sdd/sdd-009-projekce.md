# SDD-009 — Projekce

- **Stav:** platí
- **Související SDD:** [005](sdd-005-ukazatele.md), [007](sdd-007-prehled-a-import.md)

## Rozsah

Jak stránka Projekce odhaduje budoucí hodnotu výběru z jeho historie a co ukazuje. Výběr
portfolií a štítků patří [SDD-007](sdd-007-prehled-a-import.md), hodnota, vklady, investovaná
částka a časově vážený výnos [SDD-005](sdd-005-ukazatele.md).

## Popis

### Výběr a období

Projekce má výběr Štítky a Portfolia jako Přehled a sdílí ho s ním v adrese; období Přehledu
nemění. Období projekce vede přes minulost do budoucnosti: část do dneška je historie, ze které
se odhad počítá, část od dneška do konce období je projekce. Předvolby jsou Od začátku +5 let,
+10 let a +20 let; začínají první transakcí výběru a končí posledním dnem měsíce za 5, 10 nebo
20 let od dneška. Výchozí je +10 let. Vlastní období se vybírá stejným kalendářem jako na
Přehledu a povolí měsíce v budoucnu; nadpis roku ani měsíce v něm nic nevybírá. Konec období je
po dnešku a nejvýš 30 let od dneška. Období, volba vkladů a volba výnosu jsou součástí adresy.

### Historie

Historie se dělí na kalendářní měsíce. Do odhadu vstupují jen celé měsíce; první a aktuální
měsíc bývají neúplné. Z každého celého měsíce se bere logaritmus časově váženého výnosu
a součet vkladů. Výběry a přesuny přes hranici výběru do vkladů nevstupují; budoucí výběry se
nepředvídají. Projekce potřebuje aspoň 2 celé měsíce; s historií kratší než 12 celých měsíců
stránka nad projekcí varuje, že je odhad nejistý, kromě volby Jen předpoklad.

### Model

Hodnota se vyvíjí jako geometrický Brownův pohyb. Střední měsíční logaritmický výnos
a volatilitu určuje volba Výnos:

- Jen předpoklad: výnos i volatilita dlouhodobého předpokladu; historie do nich nevstupuje.
- Ukotvený: vážený průměr výnosu historie a dlouhodobého předpokladu. Váha historie je
  n / (n + m), kde n je počet celých měsíců historie a m počet měsíců, které váží jako
  předpoklad; výchozí m je 120, takže deset let historie váží stejně jako předpoklad. Výchozí
  volba.
- Jen historie: průměr měsíčních výnosů historie.

U Jen historie je volatilita výběrová směrodatná odchylka měsíčních logaritmických výnosů
historie. U Ukotveného je rozptyl vážený průměr rozptylu historie a rozptylu předpokladu; váha
historie je n / (n + 12), po 12 měsících tedy polovina a po 5 letech 83 %. Nastavené m na ni vliv
nemá.

Dlouhodobý předpoklad je průměr měsíčních logaritmických výnosů předpokladů druhů aktiv
vážený dnešní hodnotou výběru v každém druhu. Předpoklady jsou nominální roční výnosy, výchozí
ETF a fondy 7 %, Akcie 7 %, Krypto 7 %, Hotovost 3 %. Volatilita předpokladu je průměr ročních
volatilit druhů vážený stejně, výchozí ETF a fondy 16 %, Akcie 30 %, Krypto 70 %, Hotovost 0 %.

Každý uživatel si předpoklady druhů a m nastaví v Nastavení › Předpoklady projekce; dokud je nezmění, platí
výchozí. Výnos smí být od −50 do 50 %, volatilita od 0 do 200 %, m od 1 do 600 měsíců. Výběr
bez kladné dnešní hodnoty má předpoklad ETF a fondů. Nejistota odhadu průměru do simulace
nevstupuje. Simulace projde
10 000 cest po koncích měsíců od dneška do konce období; zbytek aktuálního a neúplný poslední
měsíc mají výnos i vklad v poměru dnů. Cesta začíná dnešní hodnotou výběru a neklesne pod nulu.
Simulace má pevné semínko, takže stejná data dají stejná čísla.

Scénáře v každém měsíci jsou percentily hodnot cest: Pesimistický 10., Realistický 50. (medián)
a Optimistický 90. Investováno je dnešní investovaná částka plus budoucí vklady. Zisk scénáře je
jeho hodnota minus vloženo. Pravděpodobnost ztráty je podíl cest, jejichž hodnota je pod
vloženou částkou.

### Další vklady

- Bez vkladů: roste jen dnešní hodnota.
- Jako dosud · průměr: každý měsíc průměrný měsíční vklad historie. Výchozí volba.
- Jako dosud · trend: lineární regrese měsíčních vkladů historie protažená do budoucna; záporný
  vklad se počítá jako nula.

### Stránka

Hlavička nese výběr a v jednom řádku s ní pole Od–Do a předvolby období.
Pod hlavičkou jsou dlaždice ke konci období: Pesimistický, Realistický a Optimistický s hodnotou
a ziskem, Investováno a Pravděpodobnost ztráty, každá s nápovědou s definicí. Graf ukazuje
skutečnou hodnotu a investovanou částku do dneška, svislou čáru Dnes, od ní pás mezi 10. a 90.
percentilem, tři čárkované scénáře a tečkované Investováno. Ukazatel nad budoucím měsícem ukáže tři
scénáře, vloženo a pravděpodobnost ztráty. Nad grafem je přepínač Další vklady s popisem
měsíčního vkladu a pod ním přepínač Výnos (Jen předpoklad, Ukotvený, Jen historie) s ročním
výnosem projekce a podílem historie
a předpokladu.

Karta Z čeho projekce vychází má odkaz Upravit předpoklady do Nastavení › Předpoklady projekce a ukazuje délku a rozsah historie, roční výnos historie, roční
volatilitu historie, průměrný měsíční vklad a trend vkladů za rok; u Ukotveného navíc dlouhodobý
předpoklad, váhu historie a roční výnos projekce; u Jen předpokladu navíc dlouhodobý předpoklad
a volatilitu předpokladu místo volatility historie. Tabulka Po letech má řádek za konec
každého roku a konec období: vloženo, hodnota a zisk ve třech scénářích a pravděpodobnost
ztráty. Na mobilu tabulka ukazuje jeden scénář podle přepínače, výchozí Realistický.

Drží-li výběr dnes aktivum bez ceny, stojí nad dlaždicemi upozornění s jejich symboly; projekce s nimi
nepočítá.

S méně než 2 celými měsíci historie stránka místo projekce řekne, že historie nestačí.
Částky skrývá soukromý režim.

## Rozhodnutí

- Model: proložení křivky hodnotou / geometrický Brownův pohyb z výnosů. Platí Brownův pohyb;
  hodnota obsahuje vklady, které proložená křivka promítne jako výnos.
- Scénáře: pevné odhady / percentily simulace. Platí percentily 10, 50 a 90.
- Výnosy: denní / měsíční. Platí měsíční.
- Vklady: vklady − výběry / jen vklady. Platí jen vklady.
- Krátká historie: projekci skrýt / ukázat s varováním. Platí ukázat s varováním pod 12 měsíců.
- Střední výnos: jen z historie / ukotvený k předpokladu druhů aktiv / jen předpoklad. Platí vše
  s přepínačem, výchozí ukotvený; krátká historie jinak promítá náhodu let do desetiletí.
- Volatilita u Jen předpokladu: z historie / z předpokladu druhů. Platí z předpokladu, vážený
  průměr volatilit druhů bez diverzifikace.
- Volatilita u Ukotveného: z historie / vyšší z historie a předpokladu do 12 měsíců / rozptyly
  vážené n / (n + 12). Platí vážené; krátká klidná historie jinak zúží pás a skok ve 12. měsíci by
  ho změnil naráz.
- Nejistota průměru v simulaci: ano / ne. Platí ne; u krátké historie krypta by nafoukla
  optimistický scénář o řády.

## Dopady

- [SDD-005](sdd-005-ukazatele.md): projekce bere hodnotu, vklady, investovanou částku a časově
  vážený výnos výběru.
- [SDD-007](sdd-007-prehled-a-import.md): navigace a sdílený výběr.
