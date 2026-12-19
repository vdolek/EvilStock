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
Přehledu a povolí měsíce v budoucnu. Konec období je po dnešku a nejvýš 30 let od dneška.
Období a volba vkladů jsou součástí adresy.

### Historie

Historie se dělí na kalendářní měsíce. Do odhadu vstupují jen celé měsíce; první a aktuální
měsíc bývají neúplné. Z každého celého měsíce se bere logaritmus časově váženého výnosu
a součet vkladů. Výběry a přesuny přes hranici výběru do vkladů nevstupují; budoucí výběry se
nepředvídají. Projekce potřebuje aspoň 2 celé měsíce; s historií kratší než 12 celých měsíců
stránka nad projekcí varuje, že je odhad nejistý.

### Model

Hodnota se vyvíjí jako geometrický Brownův pohyb. Střední měsíční logaritmický výnos je průměr
měsíčních výnosů historie, volatilita jejich výběrová směrodatná odchylka. Simulace projde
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

Pod hlavičkou jsou dlaždice ke konci období: Pesimistický, Realistický a Optimistický s hodnotou
a ziskem, Investováno a Pravděpodobnost ztráty, každá s nápovědou s definicí. Graf ukazuje
skutečnou hodnotu a investovanou částku do dneška, svislou čáru Dnes, od ní pás mezi 10. a 90.
percentilem, tři čárkované scénáře a tečkované Investováno. Ukazatel nad budoucím měsícem ukáže tři
scénáře, vloženo a pravděpodobnost ztráty. Nad grafem je přepínač Další vklady s popisem
měsíčního vkladu.

Karta Z čeho projekce vychází ukazuje délku a rozsah historie, roční výnos (medián), roční
volatilitu, průměrný měsíční vklad a trend vkladů za rok. Tabulka Po letech má řádek za konec
každého roku a konec období: vloženo, hodnota a zisk ve třech scénářích a pravděpodobnost
ztráty. Na mobilu tabulka ukazuje jeden scénář podle přepínače, výchozí Realistický.

S méně než 2 celými měsíci historie stránka místo projekce řekne, že historie nestačí.
Částky skrývá soukromý režim.

## Rozhodnutí

- Model: proložení křivky hodnotou / geometrický Brownův pohyb z výnosů. Platí Brownův pohyb;
  hodnota obsahuje vklady, které proložená křivka promítne jako výnos.
- Scénáře: pevné odhady / percentily simulace. Platí percentily 10, 50 a 90.
- Výnosy: denní / měsíční. Platí měsíční.
- Vklady: vklady − výběry / jen vklady. Platí jen vklady.
- Krátká historie: projekci skrýt / ukázat s varováním. Platí ukázat s varováním pod 12 měsíců.

## Dopady

- [SDD-005](sdd-005-ukazatele.md): projekce bere hodnotu, vklady, investovanou částku a časově
  vážený výnos výběru.
- [SDD-007](sdd-007-prehled-a-import.md): navigace a sdílený výběr.
