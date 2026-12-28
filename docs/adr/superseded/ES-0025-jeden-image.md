# ES-0025: Aplikace se vydává jako jeden image s průběžným a vydaným tagem

- **Stav:** Nahrazeno ES-0036
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Nasazení a provoz
- **Důvod:** doložený

## Kontext

Backend a frontend podává jeden proces ([ES-0005](../ES-0005-jeden-proces-a-jeden-origin.md))
a stav drží jen databáze mimo aplikaci ([ES-0007](../ES-0007-stav-jen-v-postgresql.md)).

## Rozhodnutí

- Aplikace se vydává jako jeden image v registru kontejnerů GitHubu. Databáze v něm není.
- Image staví vícestupňový `Dockerfile`: Node.js sestaví frontend, .NET SDK publikuje host
  a běhový image je ASP.NET na Alpine. Image nespouští lint ani testy; ty běží v CI
  ([ES-0024](../ES-0024-jedna-sada-kontrol.md)).
- Kontejner běží pod uživatelem bez práv roota. Vzorový stack mu odebírá všechny capabilities
  a zakazuje získání nových práv.
- Image nese `HEALTHCHECK` na `/health/live`.
- Každý commit v `master` publikuje tagy `edge` a `master-<sha>`. Release publikuje svou
  verzi a `latest`; prerelease jen verzi.
- `edge` se každý týden sestaví znovu bez mezipaměti kvůli opravám základních image. Dělá to
  `weekly-edge.yml`, které volá `Docker.yml`. Sestavení z jedné větve čekají ve frontě, takže se
  žádné neztratí a starší commit nepřepíše novější `edge`.
- Každý publikovaný image má attestation původu sestavení uloženou na GitHubu.

Podrobnosti nese [deploy/README.md](../../../deploy/README.md), Image a Tagy v registru.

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

- [deploy/README.md](../../../deploy/README.md)
- [Dockerfile](../../../Dockerfile), [Docker.yml](../../../.github/workflows/Docker.yml),
  [weekly-edge.yml](../../../.github/workflows/weekly-edge.yml),
  [docker-compose.yml](../../../deploy/docker-compose.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#263](https://github.com/vdolek/EvilStock/pull/263),
  [#310](https://github.com/vdolek/EvilStock/pull/310)
