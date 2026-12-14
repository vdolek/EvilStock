# SDD-007 — Přehled a Data

- **Stav:** platí
- **Související SDD:** [002](sdd-002-vzhled.md), [004](sdd-004-evidence-investic.md),
  [005](sdd-005-ukazatele.md), [006](sdd-006-zdroje-dat.md)

## Rozsah

Co ukazují stránky Přehled a Data a adresy peněženky v Nastavení, v jakých stavech a jak se
ovládají. Výpočet ukazatelů patří [SDD-005](sdd-005-ukazatele.md), nahrávání a stahování
[SDD-006](sdd-006-zdroje-dat.md), vzhled a komponenty [SDD-002](sdd-002-vzhled.md). Předlohy
stránek Přehled a Data jsou v [`docs/design/`](../design/README.md).

## Popis

### Navigace

Aplikace má stránky Přehled, Data a Nastavení. Přehled je úvodní stránka.

### Přehled: výběr, období a den

Výběr je strom platforma, účet, portfolio se zaškrtávátky. Výchozí je vše. Zaškrtnutí platformy
nebo účtu zaškrtne vše pod ním; platforma a účet ukazují, že je pod nimi zaškrtnuta jen část.
Na mobilu výběr otevírá tlačítko se shrnutím výběru; změna platí po potvrzení. Bez zaškrtnutého
portfolia Přehled nic nepočítá a vyzve k výběru.

Den „Ke dni“ je výchozí dnešek. Období je Od začátku, Letos, 12 měsíců, Měsíc nebo Vlastní;
výchozí je Od začátku. Od začátku začíná první transakcí výběru, Letos prvním dnem roku,
12 měsíců rok před dnem „Ke dni“, Měsíc 30 dní před ním; všechna čtyři končí dnem „Ke dni“.
Vlastní má pole Od a Do pro libovolný rozsah dní; den Do je zároveň dnem „Ke dni“. Den se píše
i ukazuje ve tvaru 9. 12. 2026.

### Přehled: ukazatele

Dlaždice ukazují ukazatele výběru ke dni „Ke dni“:

| Dlaždice | Obsah |
| --- | --- |
| Hodnota | hodnota ke dni; u dneška čas, ze kterého jsou ceny |
| Investováno | investovaná částka ke dni |
| Zisk | zisk za období, menším písmem zisk od začátku |
| Vklady | vklady celkem do dne |
| Výběry | výběry celkem do dne |
| Peněžně vážený výnos | výnos za období, menším písmem výnos od začátku |
| Časově vážený výnos | výnos za období, menším písmem výnos od začátku |

Výnos od začátku za dobu delší než rok je roční. Ukazatel, který nejde spočítat, ukáže pomlčku.

Graf ukazuje hodnotu a investovanou částku po dnech zvoleného období. Den pod ukazatelem nebo
prstem ukáže své datum, hodnotu, investovanou částku a zisk.

Tabulka má řádek za každé portfolio výběru a řádek Celkem: portfolio s platformou a účtem,
hodnota, investováno, zisk od začátku, časově vážený výnos za období a den dat.

Částky jsou v korunách bez haléřů s mezerou mezi tisíci. Procenta mají znaménko a jedno
desetinné místo, roční výnos dvě. Datum má tvar 8. 12. 2026.

### Přehled: varování

- Aktivum bez ceny: počet, a po rozbalení aktiva s portfolii. Počítá se s hodnotou nula.
- Nespárovaný přesun: počet, a po rozbalení den, portfolio, směr, aktivum, množství a hodnota dne
  v korunách; přesun kryptoměny, jehož zdroj zná transakci na blockchainu, má odkaz na ni
  v prohlížeči blockchainu. Odchod se počítá jako výběr, příchod jako vklad. Příchod jde potvrdit
  jako vklad, odchod jako výběr; potvrzený přesun z varování zmizí. Odchod kryptoměny jde spojit
  jako výměnu s nespárovaným příchodem jiné mince téhož účtu ze stejného nebo následujícího dne.
- Stará data: účet, jehož den dat je o víc než 7 dní starší než den „Ke dni“, má u tabulky
  upozornění s odkazem na Data.

Pod varováními je rozbalovací seznam potvrzených přesunů, když nějaký je: den, portfolio, směr,
aktivum, množství, hodnota dne a odkaz jako u nespárovaného přesunu a zda jde o vklad, výběr nebo
výměnu za jinou minci; výměna hodnotu dne nemá. Vrátit potvrzení zruší a přesun je znovu
nespárovaný; u výměny obě její strany. Seznam není varování.

Den dat portfolia je den posledního úspěšného nesmazaného nahrání nebo stažení transakcí jeho účtu.
Nahrání AnyCoinu den dat nemění. Účet s ručním zápisem má dnem dat dnešek.

### Přehled: akce a stavy

Nahrát soubor vede na stránku Data. Stáhnout ceny spustí stažení a po něm Přehled obnoví.

Bez jediné transakce ukáže Přehled prázdný stav s výzvou nahrát soubor. Načítání a chyba načtení
mají vlastní stav; chyba nabídne nový pokus.

### Data: nahrání souboru

Uživatel zvolí zdroj, export Portu, výpis Revolut, export z Trezor Suite nebo export AnyCoinu,
vybere účet zdroje, nebo založí nový zadáním názvu, a přiloží soubor CSV do 5 MB přetažením nebo
výběrem. Větší soubor stránka odmítne před odesláním. U Trezoru jde přiložit až 20 souborů
najednou; uloží se všechny, nebo žádný. AnyCoin se nahrává k účtu Trezor.

Výsledek nahrání ukáže počet nových a už známých transakcí, nová portfolia, nová aktiva,
spárované přesuny, přesuny čekající na druhou stranu a varování. Čekající přesun je vypsán se
dnem a protistranou a nabízí nahrání druhého účtu. Odmítnutý soubor ukáže, že se nic neuložilo,
a řádek s důvodem, u Trezoru i soubor. U výpisu Revolut ukáže výsledek místo portfolií a přesunů
aktiva bez zdroje ceny. U Trezoru ukáže navíc tokeny, které neuložil. U AnyCoinu ukáže počet
nových a známých nákupů, nákupy spárované s příchodem a nákupy, které na příchod čekají.

### Data: Trading 212

Karta ukazuje, zda je klíč nastaven, výsledek a čas posledního stažení, počet nových transakcí,
varování a čas dalšího plánovaného stažení. Stáhnout teď stažení vyžádá; proběhne na serveru
a karta do jeho konce ukazuje, že se stahuje. Bez klíče karta řekne, že se klíč nastavuje
v nasazení, a stažení nenabízí.

### Data: Trezor

Karta ukazuje výsledek a čas posledního stažení, počet nových transakcí, varování a čas dalšího
plánovaného stažení. Stáhnout teď stažení vyžádá; proběhne na serveru a karta do jeho konce
ukazuje, že se stahuje. Bez zadaných adres karta odkáže do Nastavení a stažení nenabízí.

### Data: zaměstnanecké akcie

Uživatel vybere účet IBI, nebo založí nový zadáním názvu, zvolí přidělení nebo prodej a zadá
den a počet kusů, u prodeje i cenu za kus a poplatek v dolarech. Den je předvyplněn dneškem.
Karta ukazuje počet kusů v držení a seznam zápisů od nejnovějšího: den, druh, kusy a u prodeje
cenu a poplatek. Zápis jde smazat; smazání se potvrzuje přímo v řádku. Odmítnutý zápis ukáže
důvod a nic neuloží.

### Data: ceny a kurzy

Každý zdroj cen a kurzů ukazuje výsledek a čas posledního stažení, počet nových řádků a varování.
Stránka ukazuje čas dalšího plánovaného stažení. Stáhnout teď spustí stažení a po dobu běhu
ukazuje průběh; běží-li už jiné stažení, stránka to řekne.

Nahrání, které přidá transakce, spustí na serveru hned stažení cen. Stránka Data i Přehled do jeho
konce ukazují, že se stahuje, a po něm se obnoví.

### Data: poslední běhy

Seznam 100 posledních nahrání a stažení od nejnovějšího: čas, zdroj, u nahrání účet, výsledek,
počet nových řádků a poznámka s chybou nebo varováním. Výsledek je V pořádku, S varováním,
Odmítnuto u nahrání, které soubor odmítlo, Selhalo u stažení, které selhalo, a Smazáno u smazaného
nahrání. Seznam se obnoví po nahrání, po stažení a tlačítkem Obnovit.

Poslední úspěšné nesmazané nahrání každého účtu jde smazat. Smazání se potvrzuje přímo v řádku.
Odebere transakce, které nahrání přidalo, a portfolia, která tím zůstanou prázdná; účet, aktiva
a ceny zůstanou. Přesun spárovaný s odebranou transakcí čeká na druhou stranu znovu. Smazání
nahrání AnyCoinu vrátí jeho spárované příchody mezi nespárované. Běh zůstane
v seznamu jako Smazáno a smazat jde pak předchozí nahrání účtu.

### Nastavení: adresy peněženky

Uživatel vybere účet Trezor, nebo založí nový zadáním názvu, vybere síť a zadá adresu, u Bitcoinu
veřejný klíč účtu. Seznam ukazuje síť a adresu každého zápisu. Adresu, která síti neodpovídá nebo
už zadaná je, stránka odmítne s důvodem. Adresa jde smazat; smazání se potvrzuje přímo v řádku
a transakce nemaže.

## Rozhodnutí

- Konec období: vlastní den / den „Ke dni“. Platí den „Ke dni“, u vlastního období zadaný polem
  Do; stránka má jeden den, ke kterému se vše vztahuje.
- Dlaždice zisku a výnosů: jen období / období a celá historie. Platí obojí, období velkým číslem.
- Den dat portfolia: den poslední transakce / den posledního úspěšného nahrání nebo stažení.
  Platí nahrání nebo stažení; portfolio bez pohybu není zastaralé.
- Upozornění na stará data: hned / po 7 dnech. Platí po 7 dnech.
- Založení účtu Portu, Revolut a Trezor: v Nastavení / u nahrání. Platí u nahrání; účet Trezor jde
  založit i u adres peněženky.
- Vrácení potvrzeného přesunu: na Přehledu pod varováními / na stránce Data / nikde. Platí na
  Přehledu; vrací se tam, kde se potvrzuje.
- Smazání nahrání: kteréhokoli / jen posledního nesmazaného nahrání účtu. Platí poslední; starší
  nahrání drží i řádky, které pozdější soubor přeskočil jako známé.
- Smazaný běh: zmizí ze seznamu / zůstane jako Smazáno. Platí zůstane.

## Dopady

- [SDD-002](sdd-002-vzhled.md): komponenty, ze kterých se obě stránky skládají.
- [SDD-006](sdd-006-zdroje-dat.md): záznam každého nahrání a stažení je zdrojem posledních běhů.
