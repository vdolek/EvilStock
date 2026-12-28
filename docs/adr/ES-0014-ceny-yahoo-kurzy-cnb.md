# ES-0014: Ceny jsou z Yahoo Finance, kurzy z ČNB a obojí se ukládá v databázi

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** API a integrace
- **Důvod:** potvrzený vlastníkem

## Kontext

Hodnota v korunách ke každému dni ([ES-0002](ES-0002-koruny-dny-a-vazene-vynosy.md)) potřebuje
denní cenu každého aktiva a kurz jeho měny. Aplikace je osobní
([ES-0001](ES-0001-osobni-evidence-investic.md)).

## Rozhodnutí

- Ceny akcií, fondů a kryptoměn jsou z Yahoo Finance. Ceny mají jeden zdroj.
- Kurzy měn a 2T repo sazba jsou z ČNB, měsíční inflace z ČSÚ.
- Ceny se ukládají neupravené o dělení akcií; dělení přichází od Yahoo jako událost a zapisuje
  se jako transakce.
- Kde zdroj aktivum nevede nebo mu část historie chybí, platí cena z vlastních nákupů
  a prodejů.
- Ceny a kurzy se ukládají po dnech do databáze a přehledy čtou jen z ní
  ([ES-0009](ES-0009-stav-se-pocita-pri-dotazu.md)). Stahuje je služba na pozadí
  ([ES-0008](ES-0008-prace-na-pozadi-se-zamkem-v-databazi.md)).
- Tržní data jsou společná všem uživatelům ([ES-0012](ES-0012-data-patri-uzivateli.md)).

Pravidla nese [SDD-005](../sdd/sdd-005-ukazatele.md), Ocenění, a
[SDD-006](../sdd/sdd-006-zdroje-dat.md), Ceny a kurzy. Hostitele, na které kontejner
přistupuje, vyjmenovává [deploy/README.md](../../deploy/README.md), Odchozí spojení.

## Zvažované alternativy

SDD-006, sekce Rozhodnutí:

- Placená služba cen akcií a fondů: platí Yahoo Finance. Důvod SDD neuvádí.
- Binance pro ceny kryptoměn: platí Yahoo Finance, protože ceny mají jeden zdroj.

## Důsledky

- Rozhraní Yahoo je neoficiální; může se změnit nebo server blokovat
  ([#15](https://github.com/vdolek/EvilStock/pull/15), Risks).
- Výpadek zdroje nezastaví přehledy: počítají z uložených cen a stažení dožene chybějící dny.
- Kryptoměna, jejíž symbol u Yahoo aplikace nezná, zdroj ceny nemá.
- Nový zdroj je nový hostitel v seznamu odchozích spojení nasazení.

## Zdroje

- [SDD-005](../sdd/sdd-005-ukazatele.md), [SDD-006](../sdd/sdd-006-zdroje-dat.md),
  [SDD-011](../sdd/sdd-011-srovnani.md), [deploy/README.md](../../deploy/README.md)
- PR [#15](https://github.com/vdolek/EvilStock/pull/15),
  [#29](https://github.com/vdolek/EvilStock/pull/29),
  [#33](https://github.com/vdolek/EvilStock/pull/33),
  [#203](https://github.com/vdolek/EvilStock/pull/203)
