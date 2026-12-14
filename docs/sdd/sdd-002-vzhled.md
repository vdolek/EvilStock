# SDD-002 — Vzhled

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md)

## Rozsah

Vizuální jazyk aplikace a jeho stavební kameny: tokeny, písma, ikony, komponenty a chování na
desktopu a mobilu. Obsah jednotlivých stránek patří SDD dané agendy.

Vizuální předloha žije v [`docs/design/`](../design/README.md) a je závazná na hodnoty. Co
předloha neukazuje, řídí tenhle dokument.

## Popis

### Tokeny

Jediný zdroj barev, písem a rozměrů je `src/App/EvilStock.App/src/styles/tokens.css`. Komponenta
nikdy nepíše hodnotu přímo; sahá na proměnnou.

Aplikace je jen tmavá. Podklad stránky #090C12, plocha karty #10151E, lišta #0D1119, linka
#222A39, text #E7ECF3, sekundární text #8D97A8, akcent #6A55F5. Zisk je zelený (#2FD08A), ztráta
červená (#FF7A87), varování žluté a informace modrá; každý význam má dvojici pozadí a textu
s kontrastem alespoň 4,5:1. Zisk a ztrátu nikdy nenese jen barva: číslo má znaménko a šipku.

### Písma

Inter na text, JetBrains Mono na částky, procenta a data, Space Grotesk jen na logo. Písma se
dodávají s aplikací, nikdy z cizí sítě. Číslice mají všude stejnou šířku, takže sloupce čísel
lícují. Velikosti 11, 12, 13, 14, 15, 18, 19, 22 a 28 px: nadpis stránky 28 px, na mobilu 22 px,
nadpis karty 18 px, tělo 14 px, popisek pole 13 px, nápověda 12 px.

### Rozměry

Rozestupy 4, 8, 12, 16, 20, 24 a 32 px. Rádius karty 14 px, pole a tlačítka 10 px. Výška pole
a tlačítka 40 px, malého tlačítka 36 px, horní lišty 60 px.

### Ikony

Jediný zdroj je registr `icons.ts` s cestami z Tabler Icons a komponenta `app-icon`. Kresba je
jednotná: tah 1,8 px, zakulacené konce, velikost 16 px v tlačítku a 18 px v poli. Každé tlačítko
a položka navigace nese ikonu vlevo od textu. Tlačítko jen s ikonou má `aria-label`. Ikona je
dekorace; význam nese text vedle ní. Emoji se nepoužívají.

### Komponenty

Obrazovka se skládá z komponent v `src/app/ui/`. Vlastní styl stránky jen rozmístí komponenty.

- `appButton` — na nativním `button` nebo `a`; varianty `primary`, `secondary`, `ghost`
  a `danger`, malá velikost, varianta jen s ikonou a varianta, která na mobilu ukáže jen ikonu
  v rámečku. Probíhající akce nahradí ikonu točícím se kolečkem.
- `app-card` — plocha s linkou; s nadpisem je pojmenovaná oblast a akce stojí vpravo od nadpisu.
- `app-page-header` — nadpis stránky, volitelný podnadpis a akce vpravo.
- `app-field` — popisek, ovládací prvek a pod ním nápověda, kterou při neplatné hodnotě nahradí
  chyba s ikonou. Povinné pole značí hvězdička.
- `app-input-frame` — rámeček pole s volitelnou ikonou na začátku a volitelným tlačítkem na konci.
- `app-date-input` — pole dne ve tvaru 9. 12. 2026 bez ohledu na jazyk prohlížeče; tlačítko
  s kalendářem otevře výběr dne prohlížeče.
- `app-password-toggle` — tlačítko na konci pole s heslem, které heslo ukáže a znovu skryje.
- `app-alert` — hláška v tónu chyba, varování, úspěch nebo informace, s ikonou tónu. Chybu čtečka
  oznámí hned, ostatní tóny zdvořile.
- `app-empty-state` — ikona, věta a volitelná výzva k akci.
- `app-badge` — krátký stav s ikonou v tónu úspěch, varování, chyba nebo informace.
- `app-select` — nativní `select` v rámečku pole.
- `app-file-drop` — plocha pro přetažení jednoho souboru s tlačítkem pro výběr; ukáže název
  a velikost vybraného souboru.
- `app-data-list` — tabulka se záhlavím sloupců; na mobilu se řádek zalomí do více řádků
  a hodnota nese popisek sloupce. Čísla jsou zarovnaná vpravo. Řaditelný sloupec má v záhlaví
  tlačítko se šipkou směru; na mobilu se řazení volí nad seznamem.
- `app-stat-tile` — dlaždice s popiskem, velkým číslem a druhým řádkem.
- `app-segmented` — přepínač jedné volby z několika vedle sebe.
- `app-check-tree` — strom zaškrtávátek; rodič je zaškrtnutý, částečně zaškrtnutý nebo prázdný.
- `app-sheet` — panel, který je na desktopu součástí stránky a na mobilu vyjede od spodního
  okraje přes obsah.
- `app-line-chart` — čárový graf řad v čase s popiskem dne pod ukazatelem i prstem. Barvy
  a písma bere z tokenů. Nadpis a legenda stojí mimo graf.

### Desktop a mobil

Obsah stránky je nejvýš 1152 px široký. Pod šířkou 640 px se zmenší nadpis stránky, tlačítko
formuláře se roztáhne přes celou šířku a řádek seznamu se zalomí do více řádků; seznam se nikdy
neposouvá do strany.

Na mobilu je hlavní navigace lišta u spodního okraje: položky vedle sebe, každá s ikonou a krátkým
popiskem, aktivní v barvě akcentu. Horní lišta nese jen logo a ikonu odhlášení.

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

## Dopady

—
