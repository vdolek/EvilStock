# SDD-003 — Přihlášení

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md), [002](sdd-002-vzhled.md)

## Rozsah

Kdo smí do aplikace, jak se přihlásí a odhlásí, jak dlouho přihlášení platí, jak se mění
heslo a čí data uživatel vidí. Oprávnění k jednotlivým agendám tu nejsou.

## Popis

### Uživatel

Uživatel má e-mail a heslo. Při startu aplikace založí uživatele z konfigurace, pokud v databázi
žádný uživatel není; existujícího uživatele konfigurace nikdy nepřepíše. Další uživatele aplikace
sama nezakládá. Heslo se pak mění jen v aplikaci. E-mail se porovnává bez ohledu na velikost písmen a okolní mezery.

Heslo má 12 až 128 znaků. Ukládá se jen jako pomalý solený otisk.

### Data uživatele

Účty, portfolia, transakce, běhy importu, adresy peněženek, daňová nastavení, štítky, klíče
zdrojů a nastavení aplikace (soukromý režim) patří uživateli, který je založil. Jiný uživatel je nevidí ani nezmění. Ceny, kurzy,
splity a srovnávací indexy jsou společné všem uživatelům a stahují se jednou pro všechny. Každý
uživatel má vlastní běh stažení cen s varováními a novými cenami jen k aktivům, která drží, nebo
která nedrží nikdo.

### Přihlášení

Bez přihlášení je dostupná jen přihlašovací stránka, přihlášení, jeho obnova, odhlášení, kontroly
stavu a verze aplikace. Kdo otevře jinou stránku,
dostane přihlašovací stránku a po přihlášení se vrátí na stránku, kterou otevřel.

Chybný e-mail i chybné heslo dostanou stejnou odpověď: „Nesprávný e-mail nebo heslo.“ Po pěti
chybných heslech k jednomu e-mailu z jedné adresy je přihlášení k tomu e-mailu z té adresy na 15
minut zamčené, i pro správné heslo, a stránka to řekne. Z jiné adresy se lze přihlásit dál.
Po 100 chybných heslech k jednomu e-mailu za hodinu ze všech adres dohromady se k tomu e-mailu
hodinu nikdo nově nepřihlásí; už přihlášená zařízení běží dál a prohlížeč, ze kterého se uživatel
v posledním roce přihlásil, se přihlásí i tak. Zámek adresy platí i pro něj a po pěti chybných
heslech z něj je na 15 minut zamčený z každé adresy. Známých prohlížečů je nejvýš deset
posledních. Neznámý e-mail se zamyká stejně
jako e-mail uživatele. Správné heslo počítadlo adresy vynuluje;
chyby starší než doba zamčení se zapomenou. Adresa je adresa IPv4, u IPv6 celá síť /64. Z jedné
adresy jde nejvýš pět pokusů o přihlášení za minutu.

### Trvání přihlášení

Přihlášení vydrží 30 dní od posledního použití, nejdéle 90 dní od zadání hesla. Každé zařízení
a prohlížeč má vlastní přihlášení. Odhlášení ukončí přihlášení zařízení, na kterém se provedlo.

Karta Přihlášená zařízení v Nastavení → Účet odhlásí uživatele ze všech zařízení. Po potvrzení ukončí
okamžitě všechna přihlášení uživatele včetně toho, ze kterého přišlo. Strop na e-mail ostatní
prohlížeče znovu zastaví; prohlížeč, ze kterého odhlášení přišlo, zůstane známý.
Když přihlášení v tomto prohlížeči mezitím skončilo, okno řekne, že ostatní zařízení mohou být dál
přihlášená.

Přihlášení drží prohlížeč v cookies, na které skript stránky nedosáhne. Zápis z cizího webu
aplikace odmítne.

### Změna hesla

Nastavení → Změna hesla chce současné heslo, nové heslo a nové heslo znovu. Chybné současné
heslo se počítá do zamčení adresy stejně jako při přihlášení z téže adresy a také do zamčení
přihlášení, ze kterého se heslo mění: po pěti chybných současných heslech je změna hesla v tom
přihlášení na 15 minut zamčená z každé adresy. Správné současné heslo obě počítadla vynuluje.
Strop na e-mail změnu hesla nepočítá ani nezastaví. Po změně skončí přihlášení na všech ostatních
zařízeních a strop na e-mail je znovu zastaví; zařízení, na kterém se heslo změnilo, zůstane
přihlášené i známé.

### Rozvržení

Tlačítko Odhlásit je na stránce Nastavení, na desktopu i v levém panelu vedle e-mailu uživatele.
Přihlašovací stránka je mimo rozvržení aplikace, bez lišty a navigace.

## Rozhodnutí

- Přihlášení: hotová identitní služba / vlastní přihlášení heslem. Platí vlastní; registrace,
  obnova hesla a správa uživatelů v aplikaci nejsou.
- Data: společná všem / oddělená po uživatelích. Platí oddělená; tržní data jsou společná.
- Uložení přihlášení: token v úložišti stránky / cookie nedostupná skriptu. Platí cookie.
- Zakládání uživatele: konfigurace přepisuje heslo / jen zakládá. Platí jen zakládá; heslo
  změněné v aplikaci restart nevrátí.
- Ostatní přihlášení po změně hesla: ponechat / ukončit. Platí ukončit.
- Odhlášení: tlačítko Odhlásit ukončí všechna přihlášení / jen toto zařízení a pro všechna je
  vlastní volba v Nastavení. Platí druhé.
- Zamčení: celý účet / e-mail a adresa. Platí e-mail a adresa; cizí pokusy nezamknou
  uživatele a zamčení neprozradí, který e-mail patří uživateli.
- Strop na e-mail: žádný / 100 pokusů za hodinu ze všech adres. Platí strop; hádání z mnoha
  adres má horní mez.
- Známý prohlížeč a strop na e-mail: platí pro všechny / známý prohlížeč ho obejde. Platí obejde;
  kdo zná e-mail, uživatele strop nezamkne.

## Dopady

—
