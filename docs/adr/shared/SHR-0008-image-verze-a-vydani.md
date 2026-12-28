# SHR-0008: Aplikace je jeden image, verzi určuje tag vydání a edge se týdně sestavuje znovu

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Aplikace běží jako kontejner z veřejného registru a z běžící aplikace má být poznat, co běží.

## Rozhodnutí

- Aplikace je jeden image v registru GitHubu (GHCR). Běží bez práv roota, má `HEALTHCHECK` a nenese
  stav.
- Push do `master` publikuje `edge` a `master-<sha>`. Push, který mění jen `docs/adr/`, nepublikuje
  nic. Vydání `vX.Y.Z` publikuje `X.Y.Z`, `X.Y`, `X`
  a `latest`; předběžné vydání jen svou verzi.
- Jiné sestavení než vydání má verzi `<poslední vydání>-edge.<počet commitů>`, lokální `0.0.0`.
  Verze, commit a data přicházejí do sestavení jako argumenty, ne ze souboru v repozitáři. Časy jsou
  v UTC podle ISO 8601.
- `GET /version` vrací verzi, commit, jeho datum a datum sestavení, bez přihlášení. Aplikace verzi
  nenápadně ukazuje a po kliknutí otevře podrobnosti.
- `edge` se v pondělí sestaví bez cache. Dělá to vlastní workflow `weekly-edge.yml`, které volá
  `Docker.yml`. Základní image jsou připnuté na digest
  ([SHR-0028](SHR-0028-pripnute-zakladni-image.md)), takže jejich opravy tím nepřijdou; obnoví se
  jen balíčky, které instaluje sám `Dockerfile`.
- Sestavení z jedné větve čekají ve frontě, takže se žádné neztratí a starší commit nepřepíše
  novější `edge`.
- Vydání sdílenou cache nečte ani do ní nezapisuje, protože do ní může zapsat kterékoli workflow.
- Image nese štítky licence a dodavatele a attestation uloženou na GitHubu. Příkaz k jejímu ověření
  je v komentáři `Docker.yml`.

## Zvažované alternativy

- Týdenní plán přímo v `Docker.yml`: GitHub vypne workflow s plánem po 60 dnech bez aktivity
  v repozitáři; s ním by přestala vycházet i vydání.
- Týdenní sestavení i pro `latest`: produkci mění jen vydání.
- Verze v souboru repozitáře. Odvozeno: každé vydání by bylo commit navíc.
- `/version` jen po přihlášení: vlastník ho chce veřejné.

## Důsledky

- Commit, který mění jen ADR, nemá image `master-<sha>` a staging zůstane na předchozím `edge`.
- Když na stagingu běží vydání ze stejného commitu, týdenní `edge` ho nenahradí.
- Po 60 dnech bez aktivity se týdenní sestavení zastaví, dokud ho někdo znovu nezapne.
- Sestavení `edge` potřebuje v historii aspoň jeden tag `v*`.
- Verzi a commit běžící aplikace zjistí každý, kdo se k ní dostane.
- Sestavení vydání bez cache trvá déle. Jak se volí číslo verze, není určeno.

## Zdroje

- `Dockerfile`, `.github/workflows/Docker.yml`, `.github/workflows/weekly-edge.yml`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
