# ES-0011: Import drží surové řádky a klíč proti zdvojení a soubor ukládá celý, nebo vůbec

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-09
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Exporty platforem se nahrávají opakovaně a jejich období se překrývají; některé nemají
identifikátor řádku ani čas ([SDD-006](../sdd/sdd-006-zdroje-dat.md), Portu). Stažení z API
a z blockchainu vrací tytéž položky znovu.

## Rozhodnutí

- Každé nahrání a stažení je běh se záznamem zdroje, času, výsledku, počtu nových transakcí
  a chyby.
- Řádky zdroje se ukládají tak, jak přišly, jako `jsonb`.
- Transakce nese klíč, podle kterého ji zdroj pozná; druhé doručení nic nepřidá.
- Soubor Portu, ve kterém chybí řádky už uložené z jeho období, uloží až potvrzení uživatele.
- Soubor se uloží celý, nebo vůbec. Řádek, kterému import nerozumí, nahrání odmítne a ukáže.
- Smazat jde jen poslední běh účtu. Zůstane v historii jako smazaný a jeho surové řádky se
  smažou.

Pravidla nese SDD-006, Nahrání souboru, a
[SDD-007](../sdd/sdd-007-prehled-a-import.md).

## Zvažované alternativy

- Uložit z chybného souboru, co jde (SDD-006, Rozhodnutí): platí odmítnout celý. Důvod SDD
  neuvádí; potvrdil ho vlastník: částečně uložený soubor nejde odlišit od úplného.
- Smazat kterýkoli běh (SDD-007, Rozhodnutí): platí poslední, protože starší nahrání drží
  i řádky, které pozdější soubor přeskočil jako známé.
- Smazaný běh z historie odstranit (SDD-007, Rozhodnutí): platí, že zůstane jako smazaný.

## Důsledky

- Opakované nebo překrývající se nahrání nic nezdvojí.
- Aplikace umí uložené řádky zpracovat znovu.
- Surové řádky drží data zdroje v plném znění; proto mizí se smazaným během
  ([#297](https://github.com/vdolek/EvilStock/pull/297)).
- Zdroj bez identifikátoru potřebuje vlastní pravidlo klíče; u Portu je to otisk řádku a pořadí
  mezi shodnými řádky dne ([#16](https://github.com/vdolek/EvilStock/pull/16)). Řádek zapsaný jinak
  nebo přejmenované portfolio dává jiný klíč; proto se chybějící uložené řádky potvrzují.

## Zdroje

- [SDD-006](../sdd/sdd-006-zdroje-dat.md), [SDD-007](../sdd/sdd-007-prehled-a-import.md)
- [RawRecord.cs](../../src/Data/EvilStock.Data/Entities/RawRecord.cs),
  [Transaction.cs](../../src/Data/EvilStock.Data/Entities/Transaction.cs)
- PR [#16](https://github.com/vdolek/EvilStock/pull/16),
  [#27](https://github.com/vdolek/EvilStock/pull/27),
  [#87](https://github.com/vdolek/EvilStock/pull/87),
  [#103](https://github.com/vdolek/EvilStock/pull/103),
  [#297](https://github.com/vdolek/EvilStock/pull/297)
