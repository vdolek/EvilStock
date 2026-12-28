# ADR-0063: Token nasazení je secret prostředí `docker-home`, které smí použít jen větev `master`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Token `DOCKER_HOME_TOKEN` spouští nasazení ([ADR-0031](0031-automaticke-nasazeni.md)).
Byl to secret repozitáře a ten přečte workflow z kterékoli větve. Token tak mohl získat každý, kdo smí
do repozitáře zapisovat. Ukázala to bezpečnostní revize.

## Rozhodnutí

- `DOCKER_HOME_TOKEN` je secret prostředí `docker-home` na GitHubu. Secret repozitáře stejného jména
  neexistuje.
- Prostředí smí použít jen workflow, které běží z větve `master`.
- Úloha `update` ve workflow `Update docker-home` běží v tomto prostředí.

Nastavení prostředí a výměnu tokenu popisuje [deploy/README.md](../../deploy/README.md).

## Zvažované alternativy

- Nechat token jako secret repozitáře: dál by ho přečetl workflow z kterékoli větve.

## Důsledky

- Nasazení po vydání funguje dál: workflow spuštěné po publikaci image běží z větve `master`.
- Ruční spuštění `Update docker-home` funguje jen z větve `master`.
- Každý běh se v repozitáři ukáže jako nasazení do prostředí `docker-home`.
- Prostředí zakládá vlastník ručně. Chybí-li, GitHub ho při prvním běhu založí bez omezení větve.

## Zdroje

- [docker-home.yml](../../.github/workflows/docker-home.yml)
- [GitHub: Managing environments for deployment](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments)
- Bezpečnostní revize a rozhodnutí vlastníka z 2026-12-28, mimo repozitář
