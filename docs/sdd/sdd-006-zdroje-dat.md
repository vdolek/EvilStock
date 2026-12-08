# SDD-006 — Zdroje dat

- **Stav:** platí
- **Související SDD:** [001](sdd-001-architektura.md), [004](sdd-004-evidence-investic.md),
  [005](sdd-005-ukazatele.md)

## Rozsah

Odkud přicházejí transakce, ceny a kurzy, jak se nahrávají a stahují a co se děje, když zdroj
selže. Co transakce znamená, patří [SDD-004](sdd-004-evidence-investic.md).

## Popis

### Přehled

| Zdroj | Způsob | Co dává |
| --- | --- | --- |
| Portu | soubor CSV za účet | transakce všech portfolií účtu |
| Trading 212 | API | transakce a pozice |
| Revolut | výpis krypto účtu | transakce |
| Trezor | blockchain podle veřejných adres, nebo export z Trezor Suite | transakce |
| AnyCoin | soubor CSV | částky zaplacené za nákupy poslané do Trezoru |
| IBI | ruční zápis | granty, přidělení a prodeje |
| ČNB | API | kurzy |
| Yahoo Finance | API | ceny akcií a fondů |
| Binance | API | ceny kryptoměn |

### Nahrání souboru

Soubor se uloží celý, nebo vůbec. Řádek, kterému import nerozumí, nahrání odmítne a ukáže.
Opakované nahrání téhož nebo překrývajícího se období nic nezdvojí; soubor proto obsahuje celé
dny. Aplikace si drží řádky tak, jak přišly, a umí je zpracovat znovu.

### Portu

Portfolio vzniká podle názvu v souboru. Převod mezi portfolii je v souborech na obou stranách
a páruje se sám. Dividenda se eviduje po zdanění. Řádky nenesou čas.

### Trading 212

Aplikace čte historii obchodů, dividend, vkladů a výběrů. Klíč k API je tajemství nasazení a do
databáze se neukládá.

### Revolut

Účet nedrží hotovost: nákup je vklad a nákup zároveň, prodej je prodej a výběr. Poplatek
z nákupu se strhává z připsaných mincí. Stake a unstake množství nemění; odměna je příjem bez
vkladu. Odeslání je přesun ven.

### Trezor

Uživatel zadá veřejné adresy; u Bitcoinu veřejný klíč účtu, ze kterého aplikace adresy odvodí.
Čtou se sítě Bitcoin, Ethereum, BNB Smart Chain, Solana a XRP a tokeny, jejichž kontrakt
uživatel zadal. Přesun mezi vlastními adresami se neeviduje, jen jeho poplatek. Výměna
v peněžence je jedna transakce.

Export z Trezor Suite nese stejné identifikátory transakcí jako blockchain; oba zdroje se
doplňují a nic nezdvojí.

Nákup z AnyCoinu se páruje s příchodem do peněženky podle mince a množství. Spárovaný příchod
je vklad v zaplacené částce.

### Ceny a kurzy

Aktivum nese symbol, pod kterým ho zdroj cen zná. Kde zdroj aktivum nevede nebo mu část
historie chybí, platí cena z vlastních nákupů a prodejů, mezi nimi poslední známá.

### Stahování

Aplikace stahuje sama, každý zdroj nejméně jednou denně, a po výpadku dožene chybějící dny.
Ceny dneška obnovuje nejméně jednou za hodinu. Ve více instancích stahuje vždy jen jedna.
Stažení jde spustit i ručně.

Každé stažení a nahrání zanechá záznam: zdroj, čas, výsledek, počet nových transakcí a chybu.
Po stažení se dopočtený stav porovná se zůstatkem, který hlásí zdroj; rozdíl je varování.
Přehled u každého portfolia ukáže den, ke kterému má data.

## Rozhodnutí

- Portu a Revolut: napodobit přihlášení uživatele / nahrát export. Platí export.
- Trezor: číst jen zůstatky / číst transakce. Platí transakce; z nich jde poznat vklad, přesun
  i odměna.
- Ceny akcií a fondů: placená služba / Yahoo Finance. Platí Yahoo Finance.
- Chybný soubor: uložit, co jde / odmítnout celý. Platí odmítnout celý.
- Plánování: knihovna pro úlohy na pozadí / vlastní služba v aplikaci. Platí vlastní služba.

## Dopady

- [SDD-001](sdd-001-architektura.md): stahování běží v procesu aplikace a ve více instancích se
  o něj dělí přes databázi; klíče zdrojů jsou tajemství z proměnných prostředí.
