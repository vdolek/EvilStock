# SHR-0012: Aplikace se serverem posílá logy a trasy přes OTLP

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Telemetrie
- **Důvod:** odvozený
- **Platí pro:** `dotnet`

## Kontext

Aplikace se serverem používaly na logy různé knihovny.

## Rozhodnutí

- Server loguje přes `ILogger` se šablonami zpráv.
- Na konzoli loguje vždy, mimo Development jako JSON s časem v UTC.
- Když je nastavené `OTEL_EXPORTER_OTLP_ENDPOINT`, jdou logy a trasy přes OpenTelemetry i na OTLP.
  Exportér se nastavuje jen proměnnými `OTEL_*`; repozitář žádný cíl nejmenuje.
- Název služby je jméno aplikace, prostředí nese `deployment.environment.name`.
- Metriky se neexportují.
- Nevzorkovaná hlavička volajícího trasu nevypne.
- Logy z prohlížeče se na server neposílají.

## Zvažované alternativy

- Serilog a sběr logů z prohlížeče: platilo dřív.
- Cíl exportu ve výchozím nastavení: každý klon by posílal logy na jmenovaný server.

## Důsledky

- Příjemce telemetrie jde vyměnit nastavením, bez změny kódu a nového image.
- Chyba v prohlížeči se na serveru neobjeví.
- Bez metrik nejde sledovat trendy.

## Zdroje

- `.claude/rules/logging.md`, `Program.cs` serveru
- Rozhodnutí vlastníka z 2026-12-25, mimo repozitář
