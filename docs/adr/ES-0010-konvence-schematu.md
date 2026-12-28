# ES-0010: Schéma drží jednotné konvence a enumerace jsou nativní typy PostgreSQL

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Model vede EF Core nad PostgreSQL. Pravidla schématu stojí v
[data.md](../../.claude/rules/data.md) a
[server.md](../../.claude/rules/server.md) bez důvodů; pravidla důvod neuvádějí
([SHR-0005](shared/SHR-0005-instrukce-pro-ai.md)). Enumerace převedl na nativní typy pull request
[#173](https://github.com/vdolek/EvilStock/pull/173) na zadání vlastníka.

## Rozhodnutí

Pravidla nese data.md, přesnost čísel konvence v `ApplicationDbContext`; zásady:

- Klíč je `Guid`, UUIDv7 generovaný klientem.
- Okamžik je UTC `timestamp with time zone`, kalendářní den `date`.
- Desetinné číslo je `numeric(38,18)`.
- Řetězec má vždy maximální délku, `jsonb` žádnou.
- Enumerace je typ `enum` PostgreSQL s názvy typu i hodnot z C#, v pořadí deklarace. Nikde se
  neváže na číslo hodnoty ([ES-0032](ES-0032-enumerace-je-vzdy-nazev.md)).
- Tabulky a sloupce mají výchozí názvy EF Core. Konvence se nastavuje nad celým modelem
  v `ApplicationDbContext`, ne po vlastnostech.
- Model nemá změnu bez migrace; hlídá to `dotnet r check-migrations` v CI. O destruktivní
  migraci rozhoduje předem vlastník ([code.md](../../.claude/rules/code.md)).

## Zvažované alternativy

- Enumerace jako čísla: dřívější stav do #173. Důvod změny pull request neuvádí.
- Jiné alternativy zapsané nejsou.

## Důsledky

- Hodnoty enumerací jsou v databázi čitelné bez kódu.
- Změna hodnot enumerace je migrace typu v databázi.
- Šifrování klíčů zdrojů a klíč proti zdvojení u Trezoru nesou název hodnoty enumerace;
  přejmenování hodnoty je změní (#173, Risks).
- Sloupec enumerace hlídá `EnumColumnTests`.

## Zdroje

- [.claude/rules/data.md](../../.claude/rules/data.md),
  [.claude/rules/code.md](../../.claude/rules/code.md)
- [ApplicationDbContext.cs](../../src/Data/EvilStock.Data/ApplicationDbContext.cs),
  [EnumColumnTests.cs](../../src/Tests/EvilStock.Tests/Data/EnumColumnTests.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#14](https://github.com/vdolek/EvilStock/pull/14),
  [#173](https://github.com/vdolek/EvilStock/pull/173)
