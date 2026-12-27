# ADR-0029: Aplikace se vydává jako jeden kontejnerový image s průběžnou a vydanou značkou

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Nasazení a provoz
- **Důvod:** doložený

## Kontext

Backend a frontend podává jeden proces ([ADR-0006](0006-jeden-proces-a-jeden-origin.md))
a stav drží jen databáze mimo aplikaci ([ADR-0008](0008-stav-jen-v-postgresql.md)).

## Rozhodnutí

- Aplikace se vydává jako jeden image v registru kontejnerů GitHubu. Databáze v něm není.
- Image staví vícestupňový `Dockerfile`: Node.js sestaví frontend, .NET SDK publikuje host
  a běhový image je ASP.NET na Alpine. Host je předkompilovaný (ReadyToRun) pro platformu
  image, aby první požadavky po startu nečekaly na překlad kódu. `TieredPGO` je vypnuté:
  profilování předkompilovaného kódu zpomalovalo další požadavky po startu. Obojí nastavuje
  projekt hostu, takže platí pro každou publikaci. Image nespouští lint ani testy;
  ty běží v CI ([ADR-0026](0026-jedna-sada-kontrol.md)).
- Kontejner běží pod uživatelem bez práv roota. Vzorový stack mu odebírá všechny capabilities
  a zakazuje získání nových práv.
- Image nese `HEALTHCHECK` na `/health/live`.
- Každý commit v `master` publikuje značku `edge` a `master-<sha>`. Release publikuje svou
  verzi a `latest`; prerelease jen verzi.
- `edge` se každý týden sestaví znovu bez mezipaměti kvůli opravám základních image. Dělá to
  `weekly-edge.yml`, které volá `Docker.yml`. Sestavení z jedné větve čekají ve frontě, takže se
  žádné neztratí a starší commit nepřepíše novější `edge`.
- Každý publikovaný image má osvědčení o původu sestavení uložené na GitHubu.

Podrobnosti nese [deploy/README.md](../../deploy/README.md), Image a Značky v registru.

## Zvažované alternativy

- Týdenní sestavení i pro `latest`: neplatí; `latest` dostane opravy základních image s dalším
  release ([#310](https://github.com/vdolek/EvilStock/pull/310), Risks).
- Release sestavený se sdílenou mezipamětí: neplatí; do ní může zapsat každý workflow
  repozitáře ([#263](https://github.com/vdolek/EvilStock/pull/263), komentář v `Docker.yml`).
- Týdenní plán přímo v `Docker.yml`: GitHub vypne workflow s plánem po 60 dnech bez aktivity
  v repozitáři; s ním by přestala vycházet i vydání.
- Jiný tvar vydání repozitář nezapisuje.

## Důsledky

- Nasazení je jeden kontejner a jeho proměnné prostředí.
- `edge` nese opravy základních image nejvýš týden staré, pokud se týdenní sestavení po 60 dnech
  bez aktivity nezastavilo; `latest` jen tak staré jako poslední
  release.
- Běhový image na Alpine nemá ICU ani časová pásma; image je přidává, protože bez nich se
  každé porovnání podle jazyka tiše změní na ordinální (komentář v `Dockerfile`).
- Mimo Development host běží jen z výstupu `dotnet publish`, tedy z image nebo z publikace.

## Zdroje

- [deploy/README.md](../../deploy/README.md)
- [Dockerfile](../../Dockerfile), [EvilStock.Host.csproj](../../src/EvilStock.Host/EvilStock.Host.csproj),
  [Docker.yml](../../.github/workflows/Docker.yml),
  [weekly-edge.yml](../../.github/workflows/weekly-edge.yml),
  [docker-compose.yml](../../deploy/docker-compose.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#263](https://github.com/vdolek/EvilStock/pull/263),
  [#310](https://github.com/vdolek/EvilStock/pull/310),
  [#351](https://github.com/vdolek/EvilStock/pull/351)
