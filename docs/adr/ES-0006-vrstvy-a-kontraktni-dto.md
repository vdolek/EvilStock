# ES-0006: Vrstvy mají jeden směr závislostí a kontraktní DTO bez mapovací vrstvy

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem

## Kontext

Vrstvy zadal vlastník při založení repozitáře.
[SDD-001](../sdd/sdd-001-architektura.md) jmenuje alternativy; důvod jednotlivých voleb neuvádí.

## Rozhodnutí

Projekty a povolené závislosti nese SDD-001, [server.md](../../.claude/rules/server.md)
a [business.md](../../.claude/rules/business.md); zásady:

- Závislosti jdou jedním směrem: Api → Business → Data. Na `Domain` smí každá vrstva, `Domain` na
  žádnou. Host skládá zbytek.
- Kontroler volá business službu a na `DbContext` nesahá.
- Business služba vrací kontraktní DTO. Druhá sada modelů ani mapovací vrstva není.
- Business služba používá `DbContext` přímo; repozitář pro entitu není.
- Entity jsou jen schéma. Čisté pravidlo je statická třída v `Domain`, vrací vlastní recordy
  a testuje se bez databáze.
- Jedna business služba na funkci, za rozhraním.

## Zvažované alternativy

SDD-001, sekce Rozhodnutí:

- Business modely s mapováním na DTO.
- Bohaté entity s doménovou logikou.
- Repozitář pro každou entitu.

## Důsledky

- Směr závislostí hlídá `LayerTests`, registraci služeb za rozhraním `ServiceInterfaceTests`.
- Změna DTO je změna API ([ES-0013](ES-0013-openapi-a-generovany-klient.md)); business vrstva zná
  tvar odpovědi API.
- Dotaz končí projekcí do DTO nebo do vstupu pravidla v `Domain`.
- Výpočty jdou testovat bez databáze, protože žijí v `Domain`.

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md),
  [.claude/rules/business.md](../../.claude/rules/business.md),
  [.claude/rules/code.md](../../.claude/rules/code.md)
- [LayerTests.cs](../../src/Tests/EvilStock.Tests/Architecture/LayerTests.cs),
  [ServiceInterfaceTests.cs](../../src/Tests/EvilStock.Tests/Architecture/ServiceInterfaceTests.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#18](https://github.com/vdolek/EvilStock/pull/18),
  [#302](https://github.com/vdolek/EvilStock/pull/302)
