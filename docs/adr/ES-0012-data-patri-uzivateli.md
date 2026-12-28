# ES-0012: Data a nastavení patří uživateli a tržní data jsou společná

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-21
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Do 2026-12-21 neměla data vazbu na uživatele. Vlastník zadal, aby měl každý uživatel data
oddělená, a nastavení uživatele, do té doby uložené v prohlížeči, chtěl mít v databázi.

## Rozhodnutí

- Řádky uživatele nesou `UserId`; jejich výčet má
  [SDD-003](../sdd/sdd-003-prihlaseni.md), Data uživatele.
- Pojmenovaný filtr dotazů EF Core `User` čte jen řádky přihlášeného uživatele, bez uživatele
  žádné.
- `UserWriteInterceptor` nový řádek označí uživatelem a cizí řádek odmítne. `UserId` je
  concurrency token, takže uživatele hlídá i úprava a smazání podle klíče.
- Povinné vazby mezi řádky uživatele jsou složené cizí klíče `(UserId, …Id)`.
- Ceny, kurzy, splity a srovnávací indexy jsou společné a stahují se jednou. Každý uživatel má
  vlastní běh stažení cen jen s tím, co se ho týká.
- Stahování Trading 212 a peněženek běží pro každého uživatele s jeho klíči
  ([ES-0008](ES-0008-prace-na-pozadi-se-zamkem-v-databazi.md)).
- Nastavení uživatele jsou řádky klíč–hodnota s hodnotou `jsonb`. Název klíče, výchozí hodnota
  a to, co klíč přijímá, jsou v kódu.

## Zvažované alternativy

- Data společná všem uživatelům (SDD-003, Rozhodnutí): platí oddělená.
- Jeden společný běh stažení cen: ukazoval by uživateli varování k aktivům, která nedrží
  ([#326](https://github.com/vdolek/EvilStock/pull/326)).
- Nastavení jen v zařízení: soukromý režim tak byl uložen do
  [#328](https://github.com/vdolek/EvilStock/pull/328); neplatil na dalších zařízeních uživatele.
- Jiné uložení nastavení zapsané není.

## Důsledky

- Oddělení drží model a databáze, ne každý dotaz zvlášť. Ruční SQL filtr nevidí a uživatele si
  hlídá samo.
- Práce bez uživatele, tedy start a stažení cen, čte řádky uživatelů jen výslovně.
- Nové nastavení je nový klíč v kódu, bez migrace.
- Oddělení hlídá `UserIsolationTests`.

## Zdroje

- [SDD-003](../sdd/sdd-003-prihlaseni.md), [SDD-006](../sdd/sdd-006-zdroje-dat.md),
  [SDD-002](../sdd/sdd-002-vzhled.md)
- [ApplicationDbContext.cs](../../src/Data/EvilStock.Data/ApplicationDbContext.cs),
  [UserWriteInterceptor.cs](../../src/Data/EvilStock.Data/Interceptors/UserWriteInterceptor.cs),
  [UserIsolationTests.cs](../../src/Tests/EvilStock.Tests/Data/UserIsolationTests.cs),
  [UserSettingKeys.cs](../../src/Business/EvilStock.Business/Settings/UserSettingKeys.cs)
- PR [#323](https://github.com/vdolek/EvilStock/pull/323),
  [#324](https://github.com/vdolek/EvilStock/pull/324),
  [#326](https://github.com/vdolek/EvilStock/pull/326),
  [#328](https://github.com/vdolek/EvilStock/pull/328),
  [#329](https://github.com/vdolek/EvilStock/pull/329)
