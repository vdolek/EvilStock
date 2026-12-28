# ES-0008: Práce na pozadí běží ve vlastní službě v procesu se zámkem v databázi

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-09
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

Ceny, kurzy, Trading 212 a peněženky se stahují samy: každý zdroj nejméně jednou denně, ceny
dneška nejméně jednou za hodinu ([SDD-006](../sdd/sdd-006-zdroje-dat.md), Stahování). Instancí
může běžet víc ([ES-0007](ES-0007-stav-jen-v-postgresql.md)) a stahovat smí vždy jen jedna.

## Rozhodnutí

- Stahování je `BackgroundService` v procesu aplikace (`DownloadWorker`).
- Každá instance každou minutu zjistí, zda je stažení na řadě: od začátku posledního běhu, který
  je zapsaný v databázi, uplynul interval.
- Která instance stažení provede, určuje advisory lock PostgreSQL.
- Ruční stažení spustí worker hned.
- Stažení Trading 212 a peněženek běží pro každého uživatele zvlášť a s jeho vlastním zámkem.
- Import souboru bere zámek na dobu své transakce.

## Zvažované alternativy

- Knihovna pro úlohy na pozadí (SDD-006, Rozhodnutí): platí vlastní služba. Důvod SDD neuvádí;
  potvrdil ho vlastník: plánem je jen interval a jediný sdílený stav je databáze, takže zámek
  i čas posledního běhu stačí vést v ní bez další závislosti.

## Důsledky

- Žádná další závislost ani úložiště úloh.
- Neúspěšné stahování na pozadí se pozná až při použití aplikace nebo v logu.
- Pooler před PostgreSQL musí běžet v režimu session
  ([deploy/README.md](../../deploy/README.md)).
- Stažení, kterému se přeruší spojení se zámkem, se zastaví.
- Běžící stažení drží jedno spojení s databází po celou dobu.
- Opakování, fronty a priority úloh nejsou; nová potřeba je nový kód.

## Zdroje

- [SDD-006](../sdd/sdd-006-zdroje-dat.md), [SDD-001](../sdd/sdd-001-architektura.md),
  [deploy/README.md](../../deploy/README.md)
- [DownloadWorker.cs](../../src/Business/EvilStock.Business/Downloads/DownloadWorker.cs),
  [PostgresDistributedLock.cs](../../src/Business/EvilStock.Business/Lock/PostgresDistributedLock.cs)
- PR [#15](https://github.com/vdolek/EvilStock/pull/15),
  [#256](https://github.com/vdolek/EvilStock/pull/256),
  [#267](https://github.com/vdolek/EvilStock/pull/267),
  [#278](https://github.com/vdolek/EvilStock/pull/278),
  [#324](https://github.com/vdolek/EvilStock/pull/324)
