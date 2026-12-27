# ADR-0033: Loguje se jeden záznam na požadavek API a výsledky, nikdy obsah

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-15
- **Oblast:** Telemetrie
- **Důvod:** doložený

## Kontext

Aplikace drží majetek uživatele a repozitář i logy mají zůstat bez částek, čísel účtů, adres
peněženek a klíčů ([ADR-0040](0040-verejny-repozitar.md)). Před 2026-12-15 dávaly stopu
i statické soubory a minutové kontroly stahování a kód logoval každé založení, změnu a smazání
entity.

## Rozhodnutí

- Trasuje se jen `/api/**`, běh na pozadí a to, co běží uvnitř nich.
- Každý požadavek na `/api/**` má jeden záznam: trasa, její hodnoty, stav, trvání a uživatel.
  Stejný záznam má i odpověď 5xx mimo `/api/**`.
- Business kód loguje jen výsledek, který záznam požadavku neukáže: počty importu a stažení,
  přihlášení s uživatelem, zamčení, opakovaně použitý token, odmítnutý import, přeskočený běh
  a změnu při startu. Založení, změnu ani smazání entity požadavkem neloguje.
- Krok, který stojí za měření, je span s počty v atributech, ne stopky ve zprávě logu.
- Výjimka se loguje celá, se zprávou i zásobníkem. U odmítnutého importu a u nastavení nebo
  klíče, který nejde přečíst, nese log jen identifikátor, protože výjimka by mohla citovat obsah.
- Tělo požadavku ani odpovědi se neloguje. Log nese identifikátory, nikdy obsah: žádné
  částky, čísla účtů, adresy peněženek ani přihlašovací údaje. Symbol a ISIN jsou veřejné kódy,
  tedy identifikátory. Hodnoty parametrů databázového příkazu loguje jen běh při vývoji.
- Span odchozího požadavku na zdroj peněženky nese jen známá slova cesty; adresa a klíč jsou
  zamaskované.
- Odchozí požadavek nenese identifikátor trasy.

Pravidla nese [logging.md](../../.claude/rules/logging.md) a
[api.md](../../.claude/rules/api.md), Secrets and logging.

## Zvažované alternativy

- Logovat založení, změnu a smazání entity: do
  [#120](https://github.com/vdolek/EvilStock/pull/120); totéž nese záznam požadavku.
- Trasovat všechno: do [#117](https://github.com/vdolek/EvilStock/pull/117)
  a [#118](https://github.com/vdolek/EvilStock/pull/118); statické soubory a minutové kontroly
  dávaly stopu na každý dotaz.
- Trvání ve zprávě logu: do #120; nahradily ho spany s počty.
- Posílat identifikátor trasy ven: neplatí; zdroje jednoho běhu by si podle něj spojily jeho
  adresy ([#265](https://github.com/vdolek/EvilStock/pull/265), komentář v `Program.cs`).

## Důsledky

- Co uživatel udělal, se dohledá ze záznamů požadavků; co přesně poslal, z logů zjistit nejde.
- Nové slovo v cestě klienta peněženky se musí přidat i do maskování, jinak se ukáže jako
  výpustka ([#239](https://github.com/vdolek/EvilStock/pull/239), Risks).
- Trasa končí na hranici aplikace; s logy cizí služby ji spojit nejde.
- Auditní stopa změn dat není; záznam požadavku říká kdo, kdy a kterou trasou, ne co změnil.

## Zdroje

- [.claude/rules/logging.md](../../.claude/rules/logging.md),
  [.claude/rules/api.md](../../.claude/rules/api.md), [deploy/README.md](../../deploy/README.md)
- [RequestLoggingMiddleware.cs](../../src/EvilStock.Host/RequestLoggingMiddleware.cs),
  [TraceSampler.cs](../../src/EvilStock.Host/TraceSampler.cs),
  [OutgoingRequestSpans.cs](../../src/EvilStock.Host/OutgoingRequestSpans.cs),
  [Spans.cs](../../src/Business/EvilStock.Business/Tracing/Spans.cs)
- PR [#117](https://github.com/vdolek/EvilStock/pull/117),
  [#118](https://github.com/vdolek/EvilStock/pull/118),
  [#120](https://github.com/vdolek/EvilStock/pull/120),
  [#237](https://github.com/vdolek/EvilStock/pull/237),
  [#239](https://github.com/vdolek/EvilStock/pull/239),
  [#265](https://github.com/vdolek/EvilStock/pull/265)
