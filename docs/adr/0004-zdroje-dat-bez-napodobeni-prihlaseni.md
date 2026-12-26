# ADR-0004: Data přicházejí stažením, exportem nebo ručním zápisem, nikdy napodobením přihlášení

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Produkt a rozsah
- **Důvod:** potvrzený vlastníkem

## Kontext

Platformy dávají data různě: Trading 212 má API, Portu a Revolut jen export, peněženka Trezor
leží na veřejném blockchainu a zaměstnanecké akcie nemají ani export transakcí
([SDD-006](../sdd/sdd-006-zdroje-dat.md), Přehled).

## Rozhodnutí

- Pořadí cest určuje [vize](../product/vision.md): stažení, kde ho zdroj umožňuje; nahrání
  souboru, kde zdroj nabízí jen export; ruční zápis, kde není ani ten.
- Ceny a kurzy se stahují samy ([ADR-0015](0015-ceny-yahoo-kurzy-cnb.md)).
- Přihlášení uživatele k platformě aplikace nenapodobuje a jeho přihlašovací údaje k platformám
  nedrží. Klíči k API stačí oprávnění ke čtení.
- Zdroje a jejich pravidla nese SDD-006.

## Zvažované alternativy

- Portu a Revolut: napodobit přihlášení uživatele (SDD-006, Rozhodnutí). Platí export; důvod SDD
  neuvádí.
- Trezor: číst jen zůstatky. Platí transakce
  ([ADR-0016](0016-penezenka-z-verejnych-adres.md)).

## Důsledky

- Zdroj s exportem stárne, dokud uživatel nenahraje nový soubor; Přehled na stará data upozorní
  ([SDD-007](../sdd/sdd-007-prehled-a-import.md)).
- Aplikace u platforem nic nezapisuje.
- Každý zdroj má vlastní import, vlastní pravidla a vlastní testy.

## Zdroje

- [docs/product/vision.md](../product/vision.md), [SDD-006](../sdd/sdd-006-zdroje-dat.md),
  [SDD-007](../sdd/sdd-007-prehled-a-import.md), [deploy/README.md](../../deploy/README.md)
- PR [#11](https://github.com/vdolek/EvilStock/pull/11),
  [#16](https://github.com/vdolek/EvilStock/pull/16),
  [#30](https://github.com/vdolek/EvilStock/pull/30),
  [#35](https://github.com/vdolek/EvilStock/pull/35),
  [#55](https://github.com/vdolek/EvilStock/pull/55)
