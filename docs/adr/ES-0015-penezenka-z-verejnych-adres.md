# ES-0015: Hardwarová peněženka se čte z blockchainu podle veřejných adres

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-14
- **Oblast:** API a integrace
- **Důvod:** doložený

## Kontext

Peněženka Trezor nemá účet ani API, ze kterého by šla historie stáhnout. Export z Trezor Suite
je ruční. Aplikace má data stahovat sama ([ES-0003](ES-0003-zdroje-dat-bez-napodobeni-prihlaseni.md)).

## Rozhodnutí

- Uživatel zadá veřejné adresy, u Bitcoinu veřejný klíč účtu. Soukromé klíče aplikace nezná.
- Aplikace čte transakce, ne jen zůstatky, na sítích Bitcoin, Ethereum, BNB Smart Chain, Solana
  a XRP. Čte jen potvrzené transakce.
- Tokeny čte podle kontraktů, které zná; token bez zdroje ceny hodnotu nemá.
- Bitcoin, Solana a XRP se čtou z veřejných služeb bez klíče. Ethereum a BNB Smart Chain se
  čtou přes službu s klíčem uživatele; bez klíče se nečtou.
- Síť, kterou se nepodaří přečíst, je varování stažení; ostatní sítě se uloží.
- Export z Trezor Suite zůstává druhou cestou a oba zdroje se doplňují
  ([ES-0011](ES-0011-import-surove-radky-a-klic-proti-zdvojeni.md)).

Pravidla nese [SDD-006](../sdd/sdd-006-zdroje-dat.md), Trezor; hostitele
[deploy/README.md](../../deploy/README.md), Odchozí spojení.

## Zvažované alternativy

SDD-006, sekce Rozhodnutí, a pull requesty:

- Číst jen zůstatky: platí transakce; z nich jde poznat vklad, přesun i odměna.
- Jednotlivé adresy Bitcoinu: platí veřejný klíč účtu; nové adresy najde aplikace sama.
- Kontrakt tokenu zadá uživatel: platí kontrakty, které zná aplikace.
- Ethereum a BNB Smart Chain jen z exportu: platí služba s klíčem; historii těchto sítí bez
  klíče žádný zdroj nedává.
- mempool.space pro Bitcoin: z nasazeného serveru padalo zhruba každé čtvrté spojení; platí
  blockstream.info se stejným rozhraním ([#75](https://github.com/vdolek/EvilStock/pull/75)).
- Blockscout pro Ethereum: od 2026-12-20 vyžaduje klíč; platí táž služba jako pro BNB Smart
  Chain ([#316](https://github.com/vdolek/EvilStock/pull/316)).

## Důsledky

- Veřejný klíč Bitcoinu ukazuje celou historii účtu; aplikaci neopouští a v databázi je
  šifrovaný, když má nasazení šifrovací klíč ([ES-0022](ES-0022-tajemstvi-a-klice-zdroju.md)).
- Adresy a klíče jsou v cestě požadavků; trasy je maskují
  ([ES-0028](ES-0028-co-se-loguje.md)).
- Ethereum a BNB Smart Chain sdílejí jeden klíč a limit bezplatného tarifu; požadavky jsou
  nejméně dvě sekundy od sebe.
- Každá síť je závislost na cizí službě, která se může změnit; dvě se za první týden měnily.

## Zdroje

- [SDD-006](../sdd/sdd-006-zdroje-dat.md), [deploy/README.md](../../deploy/README.md)
- PR [#58](https://github.com/vdolek/EvilStock/pull/58),
  [#62](https://github.com/vdolek/EvilStock/pull/62),
  [#63](https://github.com/vdolek/EvilStock/pull/63),
  [#64](https://github.com/vdolek/EvilStock/pull/64),
  [#65](https://github.com/vdolek/EvilStock/pull/65),
  [#66](https://github.com/vdolek/EvilStock/pull/66),
  [#68](https://github.com/vdolek/EvilStock/pull/68),
  [#75](https://github.com/vdolek/EvilStock/pull/75),
  [#316](https://github.com/vdolek/EvilStock/pull/316)
