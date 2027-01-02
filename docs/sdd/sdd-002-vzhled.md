# SDD-002 — Vzhled

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md)

## Rozsah

Vizuální jazyk aplikace a jeho stavební kameny: tokeny, písma, ikony, komponenty, stavba
stránky a chování na desktopu a mobilu. Obsah jednotlivých stránek patří SDD dané agendy.

## Popis

### Tokeny

Jediný zdroj barev, písem a rozměrů je `src/App/EvilStock.App/src/styles/tokens.css`. Komponenta
nikdy nepíše hodnotu přímo; sahá na proměnnou.

Aplikace je jen tmavá. Podklad stránky #090C12, plocha karty #10151E, panel a lišta #0D1119,
linka #222A39, text #E7ECF3, sekundární text #8D97A8, akcent #6A55F5. Zisk je zelený (#2FD08A),
ztráta červená (#FF7A87), varování žluté a informace modrá; každý význam má dvojici pozadí
a textu s kontrastem alespoň 4,5:1. Zisk a ztrátu nikdy nenese jen barva: číslo má znaménko
a šipku.

### Písma

Inter na text, JetBrains Mono na částky, procenta, množství a data, Space Grotesk jen na logo.
Písma se dodávají s aplikací, nikdy z cizí sítě. Číslice mají všude stejnou šířku, takže sloupce
čísel lícují. Velikosti 11, 12, 13, 14, 15, 18, 19, 20, 22, 28 a 38 px: nadpis stránky 28 px, na
mobilu 22 px, nadpis karty a modalu 18 px, tělo 14 px, řádek tabulky a popisek pole 13 px,
nápověda 12 px, číslo dlaždice 20 px, hlavní hodnota Přehledu 38 px, na mobilu 28 px.

### Rozměry

Rozestupy 4, 8, 12, 16, 20, 24 a 32 px. Nad hláškou mezi bloky stránky a pod ní je 12 px, na
mobilu 8 px jako mezi ostatními bloky. Rádius karty 14 px, modalu 16 px, pole a tlačítka 10 px.
Výška pole a tlačítka 40 px, malého tlačítka 36 px. Levý panel je široký 248 px. Na mobilu má
horní lišta 60 px a spodní navigace 52 px nad bezpečnou zónou displeje.

### Ikony

Jediný zdroj je registr `icons.ts` s cestami z Tabler Icons a komponenta `app-icon`. Kresba je
jednotná: tah 1,8 px, zakulacené konce, velikost 16 px v tlačítku a 18 px v poli. Každé
tlačítko, položka navigace, hláška, stav a nadpis karty nese ikonu vlevo od textu. Jedna ikona
má v celé aplikaci jeden význam. Tlačítko jen s ikonou má `aria-label`. Ikona je dekorace;
význam nese text vedle ní. Emoji se nepoužívají.

### Komponenty

Obrazovka se skládá z komponent v `src/app/ui/`. Vlastní styl stránky jen rozmístí komponenty.
Prvek, který se na stránkách opakuje, je komponenta, ne kopie stylu.

- `appButton` — na nativním `button` nebo `a`; varianty `primary`, `secondary`, `ghost`
  a `danger`, malá velikost, varianta jen s ikonou a varianta, která na mobilu ukáže jen ikonu
  v rámečku. Probíhající akce nahradí ikonu ikonou načítání.
- `app-spinner` — ikona načítání; jediný způsob, jak aplikace ukazuje, že něco trvá.
- `app-card` — plocha s linkou; s nadpisem je pojmenovaná oblast s ikonou a akce stojí vpravo
  od nadpisu.
- `app-page-header` — ikona, nadpis stránky s volitelnou nápovědou, stav, podnadpis a akce vpravo.
- `app-field` — popisek, ovládací prvek a pod ním nápověda, kterou při neplatné hodnotě nahradí
  chyba s ikonou. Povinné pole značí hvězdička.
- `app-input-frame` — rámeček pole s volitelnou ikonou na začátku a volitelným tlačítkem na konci.
- `app-date-input` — pole dne ve tvaru 9. 12. 2026 bez ohledu na jazyk prohlížeče; tlačítko
  s kalendářem otevře `app-calendar`. Na desktopu ho otevře i kliknutí do pole, ve kterém jde
  dál psát; psaní kalendář zavře.
- `app-date-range-input` — jedno pole se dny Od a Do a tlačítkem, které otevře kalendář pro
  výběr období s přepínačem Měsíce a Dny; kliknutí do pole ho otevře jako u `app-date-input`. Otevře se v Měsících (`app-month-calendar`), ve Dnech
  (`app-calendar`) jen u období, které nezačíná prvním a nekončí posledním dnem měsíce. Chybu
  ukáže bublina pod polem.
- `app-month-calendar` — měsíce roku v řádcích po čtvrtletích, na desktopu dva roky vedle sebe.
  Vybírá období celých měsíců dvěma kliky, nebo celý rok kliknutím na jeho nadpis; začíná prvním
  a končí posledním dnem, obojí uvnitř povoleného rozsahu. Zvýrazní aktuální měsíc a měsíc mimo
  povolený rozsah vybrat nejde.
- `app-calendar` — kalendář po měsících s týdnem od pondělí. Vybírá den, nebo období dvěma
  kliky ve dvou měsících vedle sebe, nebo celý měsíc kliknutím na jeho nadpis; z neúplného měsíce
  vybere část uvnitř povoleného rozsahu. Zvýrazní dnešek a den mimo povolený rozsah vybrat nejde.
  Na desktopu se otevírá v plovoucím panelu u pole, na mobilu vyjede od spodního okraje.
- `app-password-toggle` — tlačítko na konci pole s heslem, které heslo ukáže a znovu skryje.
- `app-alert` — hláška v tónu chyba, varování, úspěch nebo informace, s ikonou a nejvýš jednou
  akcí. Chybu čtečka oznámí hned, ostatní tóny zdvořile.
- `app-error-dialog` — okno „Něco se pokazilo“ nad vším ostatním pro nezachycenou výjimku,
  odmítnutý příslib bez obsluhy a odpověď API 5xx. Neotevře ho výpadek připojení, odpověď 4xx ani
  5xx, kterou API posílá záměrně za nedostupný cizí zdroj (Problem Details typu
  `urn:evilstock:source-unavailable`). Má popis, „Podrobnosti“, „Kopírovat“, „Zavřít“ a „Načíst
  stránku znovu“.
  „Podrobnosti“ nesou chybu, ID trasy, metodu a cestu požadavku, stránku, čas, verzi a prohlížeč,
  u chyby v prohlížeči i výpis volání; nikdy parametry adresy, ani ve výpisu volání, ani obsah požadavku
  a odpovědi.
  „Kopírovat“ je zkopíruje i sbalené. Další chyba otevřené okno nezmění. Stránka dál ukazuje
  vlastní hlášku o neúspěšném požadavku.
- `app-empty-state` — ikona, věta a volitelná výzva k akci.
- `app-badge` — krátký stav s ikonou v tónu úspěch, varování, chyba, informace nebo neutrální;
  probíhající stav nese ikonu načítání.
- `app-select` — nativní `select` v rámečku pole.
- `app-switch` — vypínač na nativním zaškrtávátku s popiskem.
- `app-file-drop` — plocha pro přetažení souboru s tlačítkem pro výběr; ukáže název a velikost
  vybraného souboru.
- `app-data-list` — tabulka se záhlavím sloupců; na mobilu se řádek zalomí do více řádků
  a hodnota nese popisek sloupce. Čísla jsou zarovnaná vpravo. Řaditelný sloupec má v záhlaví
  tlačítko se šipkou směru; na mobilu se řazení volí nad seznamem.
- `app-pager` — stránkování pod seznamem: rozsah a počet položek, počet na stránku, předchozí
  a další stránka.
- `app-stat-tile` — dlaždice s ikonou, popiskem, velkým číslem a druhým řádkem; popisek může
  nést nápovědu.
- `app-segmented` — přepínač jedné volby z několika vedle sebe.
- `app-chips` — řada čipů, z nichž jde zvolit několik naráz. Čip Vše volbu zruší; bez něj jde
  počet volby omezit a při dosažení stropu zbylé čipy zvolit nejde. Čip může nést barvu.
- `app-check-tree` — strom nebo seznam řádků se zaškrtávátkem, ikonou a volitelným počtem; rodič
  je zaškrtnutý, částečně zaškrtnutý nebo prázdný. Hledání ho zúží a nalezený text zvýrazní.
- `app-highlight` — text se zvýrazněnou částí, která odpovídá hledání; nerozlišuje velká a malá
  písmena ani háčky a čárky.
- `app-dialog` — modal nad stránkou s ikonou nebo logem, nadpisem, obsahem a případnými akcemi v patě. Zavře ho
  tlačítko, klávesa Esc i klepnutí mimo; běžící akce zavření blokuje. Na mobilu vyjede od
  spodního okraje přes celou šířku.
- `app-popover` — plovoucí panel ukotvený k tlačítku, které ho otevírá.
- `appTooltip` — krátké vysvětlení u prvku; ukáže se najetím myši, fokusem i dotykem a zavře ho
  Esc nebo dotyk jinam. `app-help` je ikona informace, která ho nese. Tooltip i okénka dne a značky
  v grafu jsou světlejší než karty a mají šipku k prvku, ke kterému patří. Okénko dne stojí vedle
  čáry dne, vpravo od ní, kde se tam nevejde, vlevo, a kde ani tam, nad místem ukazatele nebo pod
  ním.
- Text zkrácený výpustkou (…) ukáže celé znění v tooltipu, všude a bez dalšího označení v šabloně;
  text, který se vejde, tooltip nemá.
- `app-sheet` — panel, který je na desktopu součástí stránky a na mobilu vyjede od spodního
  okraje přes obsah.
- `app-busy-overlay` — obal obsahu, který se načítá znovu: starý obsah zůstane zešedlý
  a neaktivní, nad ním běží linka a stav s ikonou načítání.
- `appPrivate` — značka hodnoty, kterou soukromý režim rozmaže.
- `app-privacy-choice` — přepínač soukromého režimu: Vypnuto, Rozmazat, Upravit.
- `app-donut` — koláč s otvorem a obsahem uprostřed; najetí na výseč ji zvýrazní a ostatní
  ztlumí. Barvy výsečí jsou kategorická paleta dílů osmi barev a šedá pro Ostatní.
- `app-line-chart` — čárový graf řad v čase s popiskem dne pod ukazatelem i prstem a s výběrem
  úseku tažením, který klávesa Esc zruší. Umí plochu, čáru plnou, čárkovanou a tečkovanou, i v barvě dílu, pás
  mezi dvěma řadami, svislou čáru s popiskem a skládané plochy nebo čáry v barvách dílů s osou od
  nuly; plochu nebo čáru dílu umí zvýraznit a ostatní ztlumit. Skládané sloupce umí šrafovat
  v jejich barvě (odhad), nad sloupci ukázat částku a změnu, u úzkých sloupců zkrácenou a u ještě
  užších žádnou, a sloupce, které se nevejdou, posunout posuvníkem pod grafem; vidět jsou poslední. Denní řadu delší než dva roky kreslí po týdnech uzávěrkou
  neděle, s prvním a posledním dnem a dny popisků, značek a obchodů. Osa takové řady měří dny, takže stejná doba zabírá stejnou šířku. Barvy a písma bere z tokenů. Nadpis a legenda stojí mimo graf.

### Stálost rozvržení

Stránka při změně stavu neposkakuje: prvek, který na ní zůstává, nemění místo ani velikost.
Ovládací prvek, který právě nejde použít, zůstává na místě neaktivní. Řádek, do kterého přibývá
stav nebo tlačítko, má svou výšku předem. Zaškrtávátko je v řádku vždy. Obsah, který se načítá
znovu, drží své rozměry.

### Modaly

Zakládání, úprava, potvrzení nevratné akce a výsledek delší akce se dějí v modalu. Potvrzení
smazání říká, co se odebere a co zůstane, a jeho hlavní tlačítko je červené. Stránka pod modalem
zůstává, jak byla.

### Načítání a ukládání

Vše, co trvá, ukazuje `app-spinner`: v tlačítku místo jeho ikony a s textem, který říká, co se děje,
ve stavu, v řádku a na stránce při prvním načtení. Tlačítko, jehož akce běží, ani tlačítko, které na
ni musí počkat, nejde stisknout; najetí myší, fokus i stisk ukážou tooltip, že akce ještě probíhá.
Obsah, který se načítá znovu po změně výběru nebo po přechodu na jinou stránku seznamu, zůstává
vidět pod `app-busy-overlay`; ovládání výběru i stránkování zůstává aktivní a další změna předchozí
načítání nahradí.

### Soukromý režim

Soukromý režim má tři stavy: Vypnuto, Rozmazat a Upravit. Volí se přepínačem v levém panelu,
na mobilu ikonou v horní liště, která otevře panel s volbou, a v Nastavení. Stav je nastavení
uživatele a platí na všech jeho zařízeních; dokud ho uživatel neuloží, platí stav, který si
pamatuje zařízení, a uloží se jako jeho.

Rozmazat rozmaže všechny částky, množství mincí a počty kusů akcií, včetně osy a popisku grafu
a polí formuláře, která je nesou. Procenta, podíly, počty transakcí, data a názvy zůstávají
čitelné a barva zisku a ztráty pod rozmazáním prosvítá.

Upravit ukáže místo skutečných částek, množství mincí a počtů kusů ukázkové: všechny jsou
vynásobené jedním náhodným číslem od 0,3 do 3, mimo rozmezí 0,75 až 1,33. Číslo se vylosuje
při každém načtení aplikace a při každém zapnutí; nikam se neukládá. Součty, zisky a procenta proto sedí; ceny za kus,
procenta, podíly, počty transakcí, data a názvy jsou skutečné. Nahoře na každé stránce je
banner „Ukázkové částky“ s tlačítkem Vypnout; jak se částky upravují, neříká. Ruční zápis
zaměstnaneckých akcií je v tomto stavu zakázaný.

### Desktop a mobil

Na desktopu je vlevo panel s logem, navigací, přepínačem soukromého režimu, přihlášeným
uživatelem a odhlášením. Navigace má Přehled, Transakce a skupiny Analýzy, Import a Nastavení
s podstránkami; položka může nést tečku stavu nebo počet. Každá analýza má v panelu nápovědu
s definicí, stejnou jako vedle nadpisu své stránky.
Mimo produkci stojí vedle loga varovný odznak s názvem prostředí, bez ikony.
V pravém dolním rohu okna je nad obsahem každé stránky drobným tlumeným textem bez ikony verze
aplikace, na mobilu jen vpravo na konci Přehledu. Otevře okno s logem, názvem a verzí v záhlaví,
commitem, jeho datem a datem sestavení.

Aplikace se po návratu do okna a dál každých 15 minut zeptá serveru na verzi. Když server odpoví
jinou, než se kterou se aplikace načetla, nabídne ji lišta „Je tu nová verze“ v pravém dolním rohu,
na mobilu nad dolní lištou. Leží nad obsahem, takže nic neposune. „Načíst“ načte aplikaci znovu na
téže adrese, křížek lištu schová do dalšího otevření. Když se nenačte modul stránky nebo grafu,
protože ho nasazení nahradilo, načte se aplikace znovu sama: jen s připojením a jednou, dokud se
modul nenačte. Bez připojení zůstane hláška na stránce.
Obsah je vpravo od panelu, vystředěný a nejvýš 1560 px široký, na Přehledu 1760 px.

Pod šířkou 640 px se zmenší nadpis stránky, tlačítko formuláře se roztáhne přes celou šířku
a řádek seznamu se zalomí do více řádků; seznam se nikdy neposouvá do strany.

Na mobilu panel není. Hlavní navigace je lišta u spodního okraje: Přehled, Transakce, Analýzy,
Import a Nastavení vedle sebe, každá s ikonou a krátkým popiskem, aktivní v barvě akcentu.
Analýzy, Import a Nastavení otevřou seznam svých podstránek; podstránka má v horní liště šipku zpět a svůj název. Horní
lišta jinak nese logo a ikonu soukromého režimu. Mimo produkci v ní na každé stránce stojí
varovný odznak s názvem prostředí; dlouhý název podstránky se kvůli němu zkrátí.

Aplikace se dá nainstalovat do telefonu i počítače jako samostatná aplikace s vlastní ikonou
a bez lišty prohlížeče. Offline režim nemá; bez spojení se serverem nefunguje.

## Rozhodnutí

- Téma: světlé / tmavé / obojí. Platí jen tmavé.
- Akcent: modrý / fialový. Platí fialový; nemíchá se se zelenou zisku a červenou ztráty.
- Písma: z Google Fonts / přibalená. Platí přibalená; CSP zůstává `font-src 'self'`.
- Ikony: balíček ikon / registr cest v kódu. Platí registr; nese jen ikony, které aplikace
  používá.
- Tlačítko: vlastní element / atribut na nativním `button` a `a`. Platí atribut; zůstává
  nativní chování formuláře a odkazu.
- Graf: vlastní kresba / knihovna. Platí knihovna Apache ECharts uvnitř komponenty aplikace;
  stránky znají jen komponentu.
- Navigace na desktopu: horní lišta / levý panel. Platí levý panel; podstránky Analýz, Importu
  a Nastavení jsou vidět najednou.
- Analytické stránky na mobilu: položka za každou / jedna položka Analýzy. Platí jedna položka;
  lišta zůstává na pěti položkách.
- Šířka obsahu: celé okno / strop. Platí strop; na širokém monitoru zůstává obsah uprostřed.
- Úprava a potvrzení: přímo v řádku / v modalu. Platí modal.
- Modal: vlastní vrstva / nativní `dialog`. Platí nativní `dialog`; fokus a Esc řeší prohlížeč.
- Umístění tooltipu a plovoucího panelu: vlastní výpočet / knihovna. Platí `@floating-ui/dom`
  uvnitř komponent aplikace; vzhled zůstává vlastní.
- Soukromý režim: skrýt hodnoty / rozmazat / ukázkové částky. Platí rozmazat i ukázkové
  částky jako dva stavy; rozvržení stránky se nemění.
- Ukázkové částky: jeden násobek pro vše / jiný pro každé portfolio. Platí jeden násobek;
  poměry mezi portfolii zůstávají skutečné.
- Kde platí soukromý režim: na zařízení / u uživatele. Platí u uživatele; násobek se neukládá.
- Kalendář: prohlížeče / vlastní / knihovna. Platí knihovna cally uvnitř komponenty aplikace;
  vzhled zůstává vlastní.
- Zvýraznění hledaného textu: knihovna / vlastní. Platí vlastní.

## Dopady

—
