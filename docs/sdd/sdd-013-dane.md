# SDD-013 — Daně

- **Stav:** platí
- **Související SDD:** [004](sdd-004-evidence-investic.md), [005](sdd-005-ukazatele.md),
  [006](sdd-006-zdroje-dat.md), [007](sdd-007-prehled-a-import.md), [012](sdd-012-prijmy.md)

## Rozsah

Co stránka Daně počítá a ukazuje: podklad k přiznání k dani z příjmů fyzických osob za
kalendářní rok z prodejů cenných papírů a kryptoaktiv, z odměn kryptoaktiv, z dividend a úroků
ze zahraničí a z přidělení zaměstnaneckých akcií. Zdanění přidělení se nastavuje u účtu zaměstnaneckých akcií.
Hrubá částka dividendy a sražená daň patří [SDD-012](sdd-012-prijmy.md), ceny a kurzy
[SDD-006](sdd-006-zdroje-dat.md). Stránka je podklad, ne daňové poradenství.

## Popis

### Rozsah dat

Daně počítají za celou evidenci; stránka výběr portfolií a štítků nemá. Rok je kalendářní; stránka
nabízí roky od prvního roku s transakcí po běžný rok, výchozí je běžný rok. Rok a sazba daně jsou
v adrese, kurz roku si aplikace pamatuje.

### Dávky

Kusy cenného papíru (akcie, fond) a kryptoaktiva se vedou v dávkách po účtech. Dávka nese den
nabytí, kusy a nabývací cenu v měně, ve které byla zaplacena.

| Událost | Dávky | Příjem |
| --- | --- | --- |
| Nákup | nová dávka za zaplacenou částku včetně poplatku | |
| Přidělení akcií | nová dávka v hodnotě dne | |
| Odměna | nová dávka v hodnotě dne | hodnota dne (Odměny kryptoaktiv) |
| Dividenda v kusech | nová dávka v hodnotě dne | |
| Vklad aktiva, potvrzený příchod | nová dávka v hodnotě dne | |
| Nespárovaný nepotvrzený příchod | nová dávka s nulovou cenou a neznámou cenou | |
| Prodej | ubere nejstarší dávky | částka prodeje včetně poplatku prodeje |
| Výměna kryptoaktiva za jiné | ubere nejstarší dávky, nová dávka získaného v hodnotě dne | hodnota získaného v den výměny |
| Spárovaný přesun mezi účty | dávky přejdou i se dnem a cenou | |
| Přesun uvnitř účtu | nic | |
| Výběr aktiva, nespárovaný odchod, poplatek v kusech | ubere nejstarší dávky | žádný |
| Dělení akcií | kusy dávek v poměru dělení, cena beze změny | |
| Fúze | ubere nejstarší dávky, nové dávky převezmou jejich cenu a den nabytí | žádný |
| Spin-off | dávky původního titulu dají novým dávkám podíl ceny a den nabytí | žádný |

Převzetí dne nabytí lze u události vypnout; dávky nového titulu pak mají den události. Doplatek
fúze v hotovosti se do daní nezapočítá.

Výdaj prodeje je nabývací cena ubraných dávek a poplatek prodeje. Hotovost, směna měn
a navrácení kapitálu dávky nemají.

### Kurz

Částky v cizí měně se převádějí na koruny jedním ze dvou kurzů za celý rok:

- denní kurz ČNB dne události (o dni bez kurzu poslední známý),
- jednotný kurz: průměr kurzů ČNB posledního dne každého měsíce roku na dvě desetinná místa.

Příjem se převádí kurzem roku prodeje, nabývací cena kurzem roku nabytí. Jednotný kurz běžného
roku je předběžný, dokud není kurz posledního dne prosince; rok bez kurzu od ledna jednotný kurz
nemá. Výchozí je kurz s nižším odhadem daně a pojistného celkem; stránka ho označí jako výhodnější.

Volba kurzu na stránce Daně se uloží k roku a uživateli; ukládá ji i stisk předvoleného kurzu.
Jinde se kurz nevolí. Uložený jednotný kurz roku, který ho nemá, se nepoužije.

Nabývací cena přidělených akcií prodaných v pozdějším roce se převádí druhem kurzu roku přidělení,
takže je to částka zdaněná při přidělení. Rok přidělení bere uložený kurz; bez volby výhodnější
kurz podle odhadu daně a pojistného toho roku při sazbě daně stránky. Roky přidělení se
vyhodnocují od nejstaršího, takže odhad roku závisí jen na dřívějších. Změna volby dřívějšího roku
mění nabývací cenu v pozdějších letech. Prodej v roce přidělení se převádí kurzem přehledu.
Kurzy měn se stahují od 1. ledna roku první transakce v měně.

### Cenné papíry

Úhrn příjmů ze všech prodejů cenných papírů roku do 100 000 Kč je osvobozený celý. Nad ním je
osvobozená část prodeje z dávek držených déle než tři roky a zbytek je zdanitelný. Do úhrnu se počítají i prodeje, které test
tří let splní. V roce 2025 platí pro test strop 40 000 000 Kč osvobozených příjmů.

Dílčí základ je zdanitelný příjem minus výdaje zdanitelných dávek, nejméně nula; ztráta jednoho
prodeje se započte se zisky jiných prodejů cenných papírů téhož roku. Výdaje se uplatní nejvýš do
zdanitelných příjmů; dlaždice uvede, kolik lze uplatnit a jaká ztráta se neuplatní. Prodej se
zdanitelným příjmem do přiznání patří i při nulovém základu a dlaždice to řekne. Odhad daně je základ krát
sazba daně stránky.

| Stav prodeje | Kdy |
| --- | --- |
| Osvobozeno · limit | úhrn příjmů do 100 000 Kč |
| Osvobozeno · 3 roky | všechny dávky splnily test |
| Částečně osvobozeno | část dávek test splnila |
| Zdanitelné | žádná dávka test nesplnila |
| Ztráta · započtena | zdanitelný prodej se ztrátou |

### Kryptoaktiva

Platí totéž co pro cenné papíry s vlastním limitem 100 000 Kč a vlastním testem tří let, pro
prodeje od 15. 2. 2025. V roce 2025 se do limitu počítají jen převody od 15. 2. 2025; dřívější jsou
zdanitelné. Osvobozené příjmy nad 40 000 000 Kč za rok se poměrně zdaní. Ztráty se
započítávají jen mezi kryptoaktivy. Elektronické peněžní tokeny (stablecoiny USDC, EURC
a podobné z pevného seznamu) se do limitu nepočítají (§ 4 odst. 1 písm. zj)); test tří let pro ně
platí (písm. zk) je nevylučuje). Stránka u takto osvobozeného prodeje uvede, že se k tomu Finanční
správa nevyjádřila. Kryptoaktivum, jehož symbol vypadá jako stablecoin a v seznamu není, stránka
označí upozorněním.

### Dividendy a úroky ze zahraničí

Dividenda je ze zahraničí, když ISIN aktiva začíná jinou zemí než CZ; úrok podle sídla platformy.
Mezinárodní ISIN (XS, EU, QS) zemi neurčuje: země zdroje je neznámá a stránka to označí.
Základ je hrubá částka v korunách zaokrouhlená na celá sta dolů, daň 15 % ze základu. Podíl
sražené daně na hrubé částce se počítá jako v [SDD-012](sdd-012-prijmy.md) vždy denním kurzem a
na koruny se sražená daň převede zvoleným kurzem jako hrubá částka. Do přiznání jde po zemích nejvýš
smluvní sazba z hrubé částky země ([Smluvní sazby](#smluvní-sazby)); srážku nad ni stránka označí,
rozdíl se nárokuje jen v zahraničí. U výplaty v jiné měně než hrubá částka se označí přesah nad
1 % hrubé částky. Země bez ověřené smlouvy a neznámá země mají strop 15 % a stránka u sražené daně
řekne, že strop není ověřený.
Zápočet je nejvýš 15 % příjmů zemí, které daň srazily, a nejvýš daň ze základu; doplatek se
zaokrouhlí na celé koruny nahoru. Dividenda a úrok z českého zdroje a navrácení kapitálu do přiznání
nejdou.

#### Smluvní sazby

Nejvyšší sazba srážky z portfoliové dividendy fyzické osoby, rezidenta ČR. Ověřeno 2. 1. 2027
v textech smluv na zakonyprolidi.cz podle přehledu smluv Ministerstva financí (stav k 19. 11. 2026).
Mnohostranná úmluva 32/2020 Sb. m. s. tyto sazby nemění. Do tabulky i do kódu (`TreatyRates`)
patří jen sazba přečtená v textu smlouvy.

| Země | Sazba | Zdroj (dividendy: čl. 10 odst. 2) |
| --- | --- | --- |
| Austrálie (AU) | 15 % | 5/1996 Sb. |
| Belgie (BE) | 15 % | 95/2000 Sb. m. s. |
| Brazílie (BR) | 15 % | 200/1991 Sb. |
| Bulharsko (BG) | 10 % | 203/1999 Sb. |
| Chorvatsko (HR) | 5 % | 42/2000 Sb. m. s. |
| Dánsko (DK) | 15 % | 14/2013 Sb. m. s. |
| Estonsko (EE) | 15 % | 184/1995 Sb. |
| Finsko (FI) | 15 % | 43/1996 Sb. (odst. 1) |
| Francie (FR) | 10 % | 79/2005 Sb. m. s. |
| Hongkong (HK) | 5 % | 49/2012 Sb. m. s. |
| Indie (IN) | 10 % | 301/1999 Sb. |
| Irsko (IE) | 15 % | 163/1996 Sb. |
| Island (IS) | 15 % | 11/2001 Sb. m. s. |
| Itálie (IT) | 15 % | 17/1985 Sb. |
| Izrael (IL) | 15 % | 21/1995 Sb. |
| Japonsko (JP) | 15 % | 46/1979 Sb. |
| Jihoafrická republika (ZA) | 15 % | 7/1998 Sb. |
| Kanada (CA) | 15 % | 83/2002 Sb. m. s. |
| Korejská republika (KR) | 5 % | 1/2020 Sb. m. s. |
| Kypr (CY) | 5 % | 120/2009 Sb. m. s. |
| Lichtenštejnsko (LI) | 15 % | 8/2016 Sb. m. s. |
| Litva (LT) | 15 % | 230/1995 Sb. |
| Lotyšsko (LV) | 15 % | 170/1995 Sb. |
| Lucembursko (LU) | 10 % | 51/2014 Sb. m. s. |
| Maďarsko (HU) | 15 % | 22/1995 Sb. |
| Mexiko (MX) | 10 % | 7/2003 Sb. m. s. |
| Nizozemsko (NL) | 10 % | 138/1974 Sb., protokoly 112/1997 Sb. a 58/2013 Sb. m. s. čl. 10 nemění |
| Norsko (NO) | 15 % | 121/2005 Sb. m. s. |
| Nový Zéland (NZ) | 15 % | 75/2008 Sb. m. s. |
| Německo (DE) | 15 % | 18/1984 Sb. |
| Polsko (PL) | 5 % | 102/2012 Sb. m. s. |
| Portugalsko (PT) | 15 % | 275/1997 Sb. |
| Rakousko (AT) | 10 % | 31/2007 Sb. m. s. |
| Rumunsko (RO) | 10 % | 180/1994 Sb. |
| Singapur (SG) | 5 % | 224/1998 Sb., protokol 64/2014 Sb. m. s. sazbu nemění |
| Slovensko (SK) | 15 % | 100/2003 Sb. m. s. |
| Slovinsko (SI) | 15 % | 214/1998 Sb. |
| Tchaj-wan (TW) | 10 % | zákon 45/2020 Sb. |
| USA (US) | 15 % | 32/1994 Sb. |
| Velká Británie (GB) | 15 % | 89/1992 Sb. |
| Čína (CN) | 10 % | 65/2011 Sb. m. s. |
| Řecko (GR) | 15 % | 98/1989 Sb. (smlouva strop neurčuje) |
| Španělsko (ES) | 15 % | 23/1982 Sb. |
| Švédsko (SE) | 10 % | 9/1981 Sb. |
| Švýcarsko (CH) | 15 % | 281/1996 Sb., protokol 99/2013 Sb. m. s. |

### Odměny kryptoaktiv

Odměna je příjem podle § 10 v hodnotě dne připsání zvoleným kurzem; odměna bez ceny dne má hodnotu
nula a stránka označí chybějící cenu. Odměna ze stakingu je ostatní příjem podle § 10 odst. 1 písm. r) (druh F),
ostatní odměny (Revolut Learn) jsou bezúplatný příjem (druh G).

| Druh | Úhrn pro limit | Osvobození |
| --- | --- | --- |
| Staking | všechny platformy | úhrn do 50 000 Kč za rok |
| Bezúplatná odměna | jedna platforma (poskytovatel) | úhrn do 50 000 Kč od téhož poskytovatele za rok |

Limit stakingu platí pro úhrn všech příjmů téhož druhu; ostatní aplikace nezná a karta u stakingu
vyzve k jejich připočtení. Úhrn nad limitem je zdanitelný celý; výdaje nemá. Odhad daně je zdanitelný příjem krát sazba daně
stránky.

### Zaměstnanecké akcie

Příjem z přidělení je počet kusů krát cena akcie v den přidělení zvoleným kurzem. Karta Zdanění
přidělení u účtu ho počítá kurzem roku přidělení (bez volby výhodnějším při sazbě 23 %). U účtu
zaměstnaneckých akcií se pro každý rok nastaví zdanění: způsob a složky. Mezní sazba je součet
sazby daně, sociálního pojištění krát vyměřovací základ a zdravotního pojištění krát vyměřovací
základ; nad maximálním vyměřovacím základem se sociální pojištění nepočítá.

| Způsob | Daň | Sociální | Zdravotní |
| --- | --- | --- | --- |
| Podnikání (OSVČ) | 23 % | 29,2 % z 55 % | 13,5 % z 50 % |
| Zaměstnání | 23 % | 7,1 % | 4,5 % |
| Vlastní sazba | jedno číslo | | |

Způsob předvyplní složky a ty jdou přepsat. Rok bez nastavení ukáže příjem a daň neodhadne.
Vklad přidělení zůstává hodnota dne podle [SDD-004](sdd-004-evidence-investic.md).

### Do přiznání

Tabulka uvádí přílohu, řádek, popis a hodnotu na celé koruny s tlačítkem kopírování:

- Příloha 1: příjem z přidělení akcií k přičtení k příjmům podle § 7.
- Příloha 2, oddíl 2: druhy úplatný převod cenných papírů (D), úplatný převod kryptoaktiv (C)
  a zdanitelné odměny ze stakingu (F) a bezúplatné odměny (G), každý s příjmy, výdaji a rozdílem;
  řádky 207, 208 a 209, který se přenáší na ř. 40.
- Příloha 4: samostatný základ dividend a úroků ze zahraničí a daň zaplacená v zahraničí; ř. 414
  se přenáší na ř. 74a.

Čísla řádků platí podle tiskopisu roku; pro rok bez známého tiskopisu platí poslední známý
a stránka to uvede. Osvobozený příjem jednoho prodeje nad 5 000 000 Kč stránka označí jako povinné
oznámení. Druh přílohy 2 s prodejem nebo odměnou přes platformu se sídlem v zahraničí má ve sloupci 5 kód z;
prodej zaměstnaneckých akcií je zahraniční, když ISIN aktiva nezačíná CZ.

### Stránka

Lišta: rok, kurz s označením výhodnějšího a nápovědou, sazba daně 15
nebo 23 % (výchozí 23 %) a stažení Plný přehled (PDF), Pro úřad (PDF), XLSX a CSV. Pod ní
upozornění: rok přidělení bez zvoleného kurzu u zdanitelného prodeje přidělených akcií (jen když
má ten rok oba kurzy; odkaz Zvolit kurz vede na nejstarší takový rok), nespárovaný příchod nebo odchod kryptoaktiva (odchod se bere jako odchod bez příjmu;
šlo-li o platbu, je to prodej), chybějící cena dne, příjem bez hrubé částky, předběžný jednotný kurz.

Hlavní dlaždice Daňová povinnost za rok: daň a pojistné celkem při zvoleném kurzu a sazbě, podíl
částí, odhad obou kurzů a tabulka částí se základem daně, sazbou a daní (cenné papíry, kryptoaktiva,
odměny kryptoaktiv, jsou-li, dividendy a úroky po zápočtu, zaměstnanecké akcie s daní a pojistným)
a součtem. Celek nezahrnuje slevy na dani, zálohy ani daň z jiných příjmů.

Pod ní čtyři dlaždice s daní jako hlavní částkou: Cenné papíry, Kryptoaktiva (úhrn proti limitu,
osvobozeno, zdanitelné, výdaje, základ daně, daň), Dividendy a úroky (hrubé příjmy, základ daně
na celé stovky dolů, daň, sraženo, zápočet, daň k doplacení; odkaz na Příjmy) a Zaměstnanecké
akcie (přidělení, základ daně, daň a pojistné; odkaz na nastavení účtu). Pod nimi Do přiznání, tabulky prodejů
cenných papírů a kryptoaktiv (den, aktivum s účtem, kusy, příjem, nabývací cena, poplatky,
výsledek, držení, stav) s rozbalením prodeje na dávky a součty pod tabulkou. Karta Odměny
kryptoaktiv má řádek za druh a poskytovatele: platformy a počet připsání, druh příjmu, připsáno
v roce, ukazatel limitu a stav Osvobozeno · limit nebo Zdanitelné celé · limit překročen.

Výhled je jen u běžného roku: zbytek do limitu cenných papírů a kryptoaktiv a otevřené dávky,
které test tří let splní do tří měsíců, s nerealizovaným ziskem. Karta Zaměstnanecké akcie po
dani: přiděleno v roce, daň z přidělení, držené kusy a jejich hodnota, daň při prodeji dnes
(zisk dávek do tří let krát sazba stránky) a čistá hodnota.

### Exporty

Plný přehled obsahuje souhrn s odměnami, řádky přiznání, prodeje s dávkami, dividendy a úroky a přidělení.
Pro úřad obsahuje řádky přiznání a rozpis zdanitelných prodejů. PDF neuvádí jméno. XLSX a CSV
nesou prodeje s dávkami.

### Mobil

Daně jsou v seznamu Analýz. Přepínače jsou přes celou šířku, dlaždice pod sebou, tabulka částí má řádek na část, prodej je
karta a exporty jsou pod jedním tlačítkem. Částky skrývá soukromý režim.

## Rozhodnutí

- Párování kusů: FIFO přes celou evidenci / FIFO po účtech. Platí po účtech.
- Pořizovací cena jinde v aplikaci: FIFO / vážený průměr. Platí vážený průměr; FIFO jen v Daních.
- Odměna kryptoaktiva: příjem při připsání / jen nabytí v ceně dne. Platí příjem při připsání
  a nabytí v ceně dne.
- Úhrn pro limit: bez prodejů po testu / se všemi prodeji. Platí se všemi.
- Kurz: jen denní / denní a jednotný. Platí oba, výchozí výhodnější.
- Kurz nabývací ceny přidělených akcií: roku prodeje / roku přidělení. Platí roku přidělení
  ([ES-0038](../adr/ES-0038-kurz-roku-se-pamatuje.md)).
- Nespárovaný odchod kryptoaktiva: prodej / odchod bez příjmu. Platí odchod bez příjmu.
- Daň z přidělení akcií: z vkladu odečíst / ukázat zvlášť. Platí zvlášť; vklad je hrubá hodnota.
- Jméno v PDF: uvést / neuvádět. Platí neuvádět.

## Dopady

- [SDD-004](sdd-004-evidence-investic.md): účet zaměstnaneckých akcií nese zdanění přidělení po
  letech.
- [SDD-005](sdd-005-ukazatele.md): FIFO je jen v Daních; ukazatele zůstávají na váženém průměru.
- [SDD-006](sdd-006-zdroje-dat.md): kurzy měn se stahují od 1. ledna roku první transakce.
- [SDD-007](sdd-007-prehled-a-import.md): Daně jsou podstránka Analýz; stránka zaměstnaneckých
  akcií má kartu Zdanění přidělení.
