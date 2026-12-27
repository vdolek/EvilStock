# ADR-0032: Logy a trasy jdou přes OpenTelemetry a jejich export zapíná proměnná prostředí

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace běží v kontejneru, i ve více instancích ([ADR-0008](0008-stav-jen-v-postgresql.md)),
a sama stahuje z cizích služeb ([ADR-0009](0009-prace-na-pozadi-se-zamkem-v-databazi.md)).
Image je jeden pro každé nasazení ([ADR-0053](0053-jeden-predkompilovany-image.md)) a nemá vědět, kam
telemetrie míří.

## Rozhodnutí

- Kód loguje přes `ILogger<T>` se šablonami zpráv. Trasy vznikají z ASP.NET Core, odchozích
  požadavků, dotazů do databáze a z vlastních spanů aplikace.
- Logy a trasy se exportují přes OTLP, jen když je nastavená `OTEL_EXPORTER_OTLP_ENDPOINT`.
  Každé nastavení exportu je standardní proměnná `OTEL_*`.
- Trasuje se každý požadavek na API. Hlavička, kterou volající označí svou trasu jako
  nevzorkovanou, trasu nevypne.
- Logy jdou vždy i na konzoli, mimo Development jako JSON, s časem v UTC.
- Název služby je `evilstock`. Prostředí nese atribut `deployment.environment.name`, ne název
  služby. Instanci nese atribut `host.name`.
- Metriky se neexportují.
- Frontend telemetrii neposílá.

Podrobnosti nese [deploy/README.md](../../deploy/README.md), Telemetrie, a
[api.md](../../.claude/rules/api.md), Secrets and logging.

## Zvažované alternativy

Repozitář žádnou alternativu nezapisuje: ani knihovnu logování svázanou s jedním úložištěm,
ani export metrik, ani telemetrii z prohlížeče. OpenTelemetry bylo součástí zadání při
založení aplikace.

## Důsledky

- Cíl telemetrie se mění proměnnou prostředí, bez nového image. Přijme ji cokoli, co mluví
  OTLP; README nese příklad nastavení pro Seq a lokální Aspire Dashboard.
- Bez nastaveného exportu zůstávají jen logy na konzoli kontejneru.
- Chyby v prohlížeči se na server nedostanou; vidět je jen to, co skončí chybou požadavku na
  API.
- Bez metrik není z čeho postavit sledování trendů; trvání kroku nese span
  ([ADR-0033](0033-co-se-loguje.md)).

## Zdroje

- [SDD-001](../sdd/sdd-001-architektura.md), [deploy/README.md](../../deploy/README.md),
  [.claude/rules/api.md](../../.claude/rules/api.md)
- [Program.cs](../../src/EvilStock.Host/Program.cs),
  [TraceSampler.cs](../../src/EvilStock.Host/TraceSampler.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#117](https://github.com/vdolek/EvilStock/pull/117),
  [#333](https://github.com/vdolek/EvilStock/pull/333)
