# ES-0022: Tajemství jsou jen v proměnných prostředí a klíče zdrojů šifrované v databázi

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-15
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

Repozitář je veřejný ([SHR-0010](shared/SHR-0010-verejne-repozitare-bez-licence.md)).
Aplikace potřebuje tajemství
nasazení a klíče ke zdrojům dat, které patří jednotlivým uživatelům
([ES-0012](ES-0012-data-patri-uzivateli.md)). Do 2026-12-15 byly klíče zdrojů proměnnými
prostředí nasazení.

## Rozhodnutí

- Nastavení bez tajemství je v `appsettings.json` a přepisuje se proměnnými prostředí.
- Tajemství nasazení (připojení k databázi, podpisový klíč tokenů, šifrovací klíč) přicházejí
  jen z proměnných prostředí. Repozitář žádné nenese.
- Klíče zdrojů dat zadává uživatel v Nastavení. V databázi jsou zašifrované (AES-256-GCM)
  šifrovacím klíčem nasazení.
- Uložený klíč aplikace nikdy nevrací; ukáže jen, že je nastaven, a poslední tři znaky. Před
  uložením ho ověří u služby.
- Z proměnných prostředí se klíče zdrojů nečtou; host se s nimi odmítne spustit.
- Stejným klíčem je šifrovaný veřejný klíč účtu Bitcoinu
  ([ES-0015](ES-0015-penezenka-z-verejnych-adres.md)). Bez šifrovacího klíče nasazení se uloží
  nezašifrovaný a zašifruje se při prvním startu s klíčem.
- Žádná odpověď API nenese tajemství: tokeny jdou jen v cookies a klíče zdrojů se jen zapisují.
  Veřejný klíč účtu Bitcoinu v seznamu adres peněženek se za tajemství nepovažuje.

Pravidla nese [SDD-001](../sdd/sdd-001-architektura.md), Konfigurace,
[SDD-006](../sdd/sdd-006-zdroje-dat.md), Klíče zdrojů, a
[deploy/README.md](../../deploy/README.md), Konfigurace.

## Zvažované alternativy

- Klíče zdrojů jako tajemství nasazení (SDD-006, Rozhodnutí): platí databáze; klíč se mění bez
  nového nasazení a v nasazení zůstává jen šifrovací klíč.
- Šifrovat adresy všech sítí: neplatí. Šifrovaný je jen veřejný klíč Bitcoinu; adresy
  ostatních sítí zůstávají čitelné ([#306](https://github.com/vdolek/EvilStock/pull/306)). Je to
  záměr vlastníka; důvod pull request neuvádí.

## Důsledky

- Ztráta nebo změna šifrovacího klíče znamená zadat klíče zdrojů a veřejný klíč Bitcoinu znovu.
- Všechny instance mají stejný šifrovací klíč i podpisový klíč tokenů.
- Bez šifrovacího klíče klíč zdroje uložit nejde a zdroj se nestahuje.
- Záloha databáze bez šifrovacího klíče klíče zdrojů neobnoví.
- Pravidelná výměna šifrovacího klíče by znamenala zadat klíče zdrojů znovu (odvozeno).
- Kdy se tajemství mění, určuje [SHR-0013](shared/SHR-0013-zranitelnosti-a-klice.md).

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [SDD-006](../sdd/sdd-006-zdroje-dat.md),
  [.claude/rules/api.md](../../.claude/rules/api.md), [deploy/README.md](../../deploy/README.md)
- [SourceKeyCipher.cs](../../src/Business/EvilStock.Business/SourceKeys/SourceKeyCipher.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#104](https://github.com/vdolek/EvilStock/pull/104),
  [#306](https://github.com/vdolek/EvilStock/pull/306)
