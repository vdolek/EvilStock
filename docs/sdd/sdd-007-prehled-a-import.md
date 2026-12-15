# SDD-007 — Přehled, Import a Nastavení

- **Stav:** platí
- **Související SDD:** [002](sdd-002-vzhled.md), [004](sdd-004-evidence-investic.md),
  [005](sdd-005-ukazatele.md), [006](sdd-006-zdroje-dat.md)

## Rozsah

Co ukazují stránky Přehled, Import a Nastavení, v jakých stavech a jak se ovládají. Výpočet
ukazatelů patří [SDD-005](sdd-005-ukazatele.md), nahrávání a stahování
[SDD-006](sdd-006-zdroje-dat.md), přihlášení a změna hesla [SDD-003](sdd-003-prihlaseni.md),
vzhled, komponenty a soukromý režim [SDD-002](sdd-002-vzhled.md). Předlohy stránek jsou
v [`docs/design/`](../design/README.md).

## Popis

### Navigace

Aplikace má Přehled, Import a Nastavení. Přehled je úvodní stránka. Import má podstránky Stav
zdrojů, Portu, Trading 212, Revolut, Trezor, Zaměstnanecké akcie, Ceny a kurzy a Přesuny.
Nastavení má podstránky Štítky, Připojení, Adresy peněženky a Účet.

Zdroj v navigaci nese tečku svého stavu: zelenou v pořádku, žlutou při varování nebo starých
datech, červenou po selhání posledního běhu. Přesuny nesou počet nespárovaných přesunů.

### Přehled: výběr, období a den

Výběr, období a den jsou v liště nad obsahem. Výběr má dva režimy, Štítky a Portfolia. Platí vždy
právě jeden a přepíná se v liště. Stránka se otevře v režimu Štítky se vším zaškrtnutým; když
žádný štítek není, v režimu Portfolia a přepínač se neukáže.

V režimu Štítky jsou v liště štítky jako zaškrtávací položky s položkou Vše; změna platí hned.
Položka Bez štítku vybírá portfolia bez štítku a ukáže se, jen když nějaké je. Vybraná jsou
portfolia všech zaškrtnutých štítků; portfolio s více štítky se počítá jednou.

V režimu Portfolia je v liště tlačítko s počtem vybraných portfolií. Otevře panel se stromem
platforma, účet, portfolio se zaškrtávátky, hledáním a volbami Vybrat vše a Zrušit výběr; změna
platí po potvrzení. Zaškrtnutí platformy nebo účtu zaškrtne vše pod ním; platforma a účet
ukazují, že je pod nimi zaškrtnuta jen část.

Podnadpis stránky shrnuje výběr, například 2 z 5 štítků, 7 portfolií. Na mobilu výběr
i přepínač otevírá tlačítko se shrnutím výběru; změna platí po potvrzení. Bez zaškrtnutého
štítku nebo portfolia Přehled nic nepočítá a vyzve k výběru.

Den „Ke dni“ je výchozí dnešek. Období je Od začátku, Letos, 12 měsíců, 3 měsíce, Měsíc nebo
Vlastní; výchozí je Od začátku. Od začátku začíná první transakcí výběru, Letos prvním dnem
roku, 12 měsíců rok před dnem „Ke dni“, 3 měsíce 90 dní a Měsíc 30 dní před ním; všech pět končí
dnem „Ke dni“. Vlastní má pole Od a Do pro libovolný rozsah dní; den Do je zároveň dnem
„Ke dni“. Den se píše i ukazuje ve tvaru 9. 12. 2026.

Režim, zaškrtnutí, období a den jsou součástí adresy stránky. Adresa otevře Přehled se stejným
výběrem; výchozí stav adresu nemění a štítek nebo portfolio, které už není, adresa přeskočí.
Tlačítko v liště adresu zkopíruje. Jinak si stránka režim ani zaškrtnutí nepamatuje.

Po změně výběru, období nebo dne zůstává předchozí obsah vidět zešedlý a neaktivní, dokud
nedorazí nový.

### Přehled: ukazatele

Vedle grafu jsou dlaždice s ukazateli výběru ke dni „Ke dni“:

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

Graf ukazuje hodnotu a investovanou částku po dnech zvoleného období. Den pod ukazatelem nebo
prstem ukáže své datum, hodnotu, investovanou částku a zisk. Tažením myší v grafu se vybere úsek
dní; po puštění se období přepne na Vlastní s vybraným Od a Do. Zpět u grafu vrátí období a den
před přiblížením. Dotykem se úsek nevybírá.

Dlaždice, graf a varování jsou v obou režimech výběru stejné; liší se jen tabulka. V režimu
Portfolia má tabulka řádek za každé portfolio výběru: portfolio s platformou a účtem, hodnota,
podíl, investováno, zisk od začátku, časově vážený výnos za období a den dat. Vypínač Skrýt
prázdná skryje portfolia s nulovou hodnotou a ukáže jejich počet; je zapnutý. V režimu Štítky má
tabulka řádek za každý zaškrtnutý štítek včetně Bez štítku: název a tytéž ukazatele za všechna
portfolia štítku dohromady. Den dat štítku je nejstarší den dat jeho portfolií. Štítek bez
portfolií má nulové částky a den dat pomlčku. Podíl je hodnota řádku dělená hodnotou výběru.
Tabulka nemá řádek součtu.

Tabulka se řadí kliknutím na záhlaví sloupce; druhé kliknutí pořadí obrátí. Na mobilu se sloupec
a směr volí nad seznamem. Výchozí je hodnota sestupně, i po přepnutí režimu.

Částky jsou v korunách bez haléřů s mezerou mezi tisíci. Procenta mají znaménko a jedno
desetinné místo, roční výnos dvě. Datum má tvar 8. 12. 2026.

### Přehled: varování

Varování je krátká hláška s odkazem tam, kde se řeší:

- Nespárované přesuny: počet a odkaz na Přesuny.
- Stará data: účet, jehož den dat je o víc než 7 dní starší než den „Ke dni“, se dnem dat
  a odkazem na stránku svého zdroje. Den dat portfolia i štítku, který je takto starý, je
  v tabulce zvýrazněný.
- Aktiva bez ceny: počet a odkaz na Ceny a kurzy. Počítají se s hodnotou nula.

Den dat portfolia je den posledního úspěšného nesmazaného nahrání nebo stažení transakcí jeho účtu.
Nahrání AnyCoinu den dat nemění. Účet s ručním zápisem má dnem dat dnešek.

### Přehled: akce a stavy

Stáhnout ceny spustí stažení a po něm Přehled obnoví. Bez jediné transakce ukáže Přehled prázdný
stav s odkazem do Importu. První načtení a chyba načtení mají vlastní stav; chyba nabídne nový
pokus.

### Import: stav zdrojů

Stránka ukazuje za každý zdroj jeho účty, čas a výsledek posledního běhu, den dat, stav a hlavní
akci: nahrát soubor, stáhnout teď nebo nový zápis. Řádek vede na stránku zdroje. Nad seznamem je
počet zdrojů v pořádku, čas posledního a dalšího stažení a počet nespárovaných přesunů s odkazem
na Přesuny. Stáhnout vše teď vyžádá stažení všech automatických zdrojů.

### Import: stránka zdroje

Každý zdroj má stránku se stejnou stavbou: nahoře stav a hlavní akce, vedle účty zdroje s počtem
portfolií a transakcí a dnem dat, pod tím historie běhů jen tohoto zdroje.

Historie běhů je od nejnovějšího a stránkuje se po 20: čas, účet nebo zdroj, výsledek, počet
nových řádků a poznámka s chybou nebo varováním. Výsledek je V pořádku, S varováním, Odmítnuto
u nahrání, které soubor odmítlo, Selhalo u stažení, které selhalo, a Smazáno u smazaného běhu.
U zdroje, který se stahuje sám, vypínač Skrýt běhy beze změn skryje úspěšná stažení bez nových
řádků a bez varování a ukáže jejich počet; je zapnutý. Historie se obnoví po nahrání, po stažení
a tlačítkem.

Poslední úspěšný nesmazaný běh účtu, který přidal transakce, jde smazat: nahrání souboru
i stažení z Trading 212 a z veřejných adres. Smazání se potvrzuje v modalu, který říká, co se
odebere. Odebere transakce, které běh přidal, a portfolia, která tím zůstanou prázdná; účet,
aktiva a ceny zůstanou. Přesun spárovaný s odebranou transakcí čeká na druhou stranu znovu.
Smazání nahrání AnyCoinu vrátí jeho spárované příchody mezi nespárované. Běh zůstane v historii
jako Smazáno a smazat jde pak předchozí běh účtu. Smazané stažení přinese další stažení znovu.
Stažení cen a kurzů smazat nejde.

### Import: nahrání souboru

Portu a Revolut se nahrávají na své stránce, export z Trezor Suite a export AnyCoinu na stránce
Trezor. Uživatel vybere účet zdroje, nebo založí nový v modalu zadáním názvu, a přiloží soubor
CSV do 5 MB přetažením nebo výběrem. Větší soubor stránka odmítne před odesláním. U Trezoru jde
přiložit až 20 souborů najednou; uloží se všechny, nebo žádný. AnyCoin se nahrává k účtu Trezor.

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

### Import: Trezor

Stránka ukazuje výsledek a čas posledního stažení z veřejných adres, počet nových transakcí,
varování, čas dalšího plánovaného stažení a sítě s počtem adres. Stáhnout teď stažení vyžádá;
proběhne na serveru a stránka do jeho konce ukazuje, že se stahuje. Bez zadaných adres stránka
odkáže na Adresy peněženky a stažení nenabízí.

### Import: zaměstnanecké akcie

Uživatel vybere účet IBI, nebo založí nový v modalu zadáním názvu. Stránka ukazuje počet kusů
v držení, přidělených a prodaných a seznam zápisů od nejnovějšího: den, druh, kusy a u prodeje
cenu a poplatek. Nový zápis se zadává v modalu: přidělení nebo prodej, den a počet kusů,
u prodeje i cena za kus a poplatek v dolarech. Den je předvyplněn dneškem. Zápis jde smazat;
smazání se potvrzuje v modalu. Odmítnutý zápis ukáže důvod a nic neuloží.

### Import: ceny a kurzy

Každý zdroj cen a kurzů ukazuje výsledek a čas posledního stažení, počet nových řádků, rozsah
a varování. Stránka ukazuje čas dalšího plánovaného stažení a aktiva bez ceny s jejich portfolii.
Stáhnout teď spustí stažení a po dobu běhu ukazuje průběh; běží-li už jiné stažení, stránka to
řekne.

Nahrání, které přidá transakce, spustí na serveru hned stažení cen. Import i Přehled do jeho
konce ukazují, že se stahuje, a po něm se obnoví.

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

Stránka ukazuje za Trading 212 a za službu pro BNB Smart Chain, zda je klíč nastaven, kdy byl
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

### Nastavení: účet

Stránka ukazuje přihlášeného uživatele, vypínač soukromého režimu a změnu hesla.

## Rozhodnutí

- Konec období: vlastní den / den „Ke dni“. Platí den „Ke dni“, u vlastního období zadaný polem
  Do; stránka má jeden den, ke kterému se vše vztahuje.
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
- Výběr úseku v grafu: na všech zařízeních / jen myší. Platí jen myší; dotyk v grafu ukazuje
  hodnoty dne.
- Klíče zdrojů: v nasazení / v Nastavení. Platí Nastavení.

## Dopady

- [SDD-002](sdd-002-vzhled.md): komponenty, ze kterých se stránky skládají, a soukromý režim.
- [SDD-006](sdd-006-zdroje-dat.md): záznam každého nahrání a stažení je zdrojem historie běhů;
  klíče zdrojů se ukládají zašifrované.
