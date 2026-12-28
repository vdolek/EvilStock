# SHR-0009: Aplikace má produkci a staging a nasazuje se sama; schválením produkce je vydání

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Nové funkce se mají zkoušet, aniž by zasáhly data, která se skutečně používají.

## Rozhodnutí

- Produkce je skutečné používání se skutečnými daty, staging je zkoušení na oddělených datech.
  Staging se chová jako produkce.
- `edge` jde sám do stagingu, vydání do produkce. Další schválení není.
- Vydává vlastník, když chce nasadit do produkce.
- Po publikaci image spustí workflow repozitáře nasazení v docker-home a předá mu `edge`, nebo verzi
  vydání. Ručně jde spustit se zvolenou verzí, jen z `master`.
- Mimo produkci aplikace s přihlášením ukazuje název prostředí a server ho uvádí v logách.
- V .NET aplikaci prostředí určuje `ASPNETCORE_ENVIRONMENT`, bez něj platí Production. Development
  je jen pro vývoj.
- `deploy/README.md` popisuje nasazení a postupy výměny klíčů.

## Zvažované alternativy

- Schválení před produkcí: vlastník bere jako schválení samo vydání.
- Čekat, až novou verzi najde nástroj na aktualizace, i po pobídnutí po publikaci: nasazení se
  zpožďovalo a čerstvý image mohl minout.

## Důsledky

- Aplikace potřebuje token, který smí spustit workflow v docker-home ([SHR-0027](SHR-0027-token-nasazeni-v-prostredi.md)). Bez něj nebo s prošlým
  se nenasadí; publikace image tím dotčená není.
- Každý commit v `master` míří na staging.
- Chybné vydání se dostane do produkce bez zastávky. Návrat po migraci databáze se předem neřeší
  ([SHR-0014](SHR-0014-navrat-verze-a-dohled.md)).
- Zálohy se řeší zvlášť.

## Zdroje

- `.github/workflows/docker-home.yml`, `deploy/README.md`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
