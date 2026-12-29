# SHR-0040: Závislosti posouvá Renovate a drobné aktualizace se po úspěšné CI slučují samy

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Vlastník chce jeden nástroj pro všechny repozitáře a všechno aktuální co nejdřív, hlavně kvůli
bezpečnosti. docker-home používá aktualizace, které Dependabot neumí: tagy s příponou sestavení
a verze nástrojů v proměnných workflow.

## Rozhodnutí

- Aktualizace otevírá GitHub App Renovate (Mend) podle `renovate.json`, v kteroukoli dobu.
- Jak dlouho aktualizace čeká a co se otevře až po zaškrtnutí v Dependency Dashboard, říká
  [SHR-0041](SHR-0041-kdy-se-otevre-aktualizace.md).
- Drobné a opravné verze jdou jedním pull requestem za ekosystém, velké zvlášť; těsně svázané
  balíčky spolu, `global.json` s image SDK v jedné skupině.
- Aktualizace na drobnou a opravnou verzi, nový digest image a připnutí sloučí po úspěšné CI
  workflow `renovate-merge` přes GitHub App s bypassem pravidel větve. Ověří autora, commit, kdo
  přidal štítek, commity, změněné soubory, všechny kontroly a stavy commitu.
- Pull request, který člověk komentoval nebo k němu dal jiné review než schválení, workflow neslučuje.
- Hlavní verzi a přesunutý tag akce (nový commit pod stejnou verzí) slučuje vlastník.
- Pull request nese štítek `renovate` a k němu `automerge`, nebo `major`. Přesunutý tag akce nese
  jen `renovate` a jeho popis varuje, proč je rizikový a co před sloučením zkontrolovat.
- Upozornění Dependabotu jsou zapnutá, Renovate je čte. Dependabot security updates jsou vypnuté.

## Zvažované alternativy

- Dependabot v pondělí s odkladem sedm dní a sloučení vlastníkem: platilo dřív.
- Automerge přímo v Renovate: pravidla větve žádají schválení vlastníkem.

## Důsledky

- Drobná aktualizace se dostane do `master` a odtud na staging bez člověka. Chybu nebo podvržené
  vydání zachytí jen odklad a CI.
- App Renovate má do repozitáře zápis včetně workflow.
- Skupinový pull request spojuje nesouvisející balíčky; selže-li kvůli jednomu, stojí všechny.
- Verze akcí se v repozitářích na čas liší; kontrola shody je proto neporovnává.
- Sloučení čeká na ostatní kontroly nejvýš deset minut, potom běh selže a pull request zůstane
  otevřený.

## Zdroje

- `renovate.json`, `.github/workflows/renovate-merge.yml`, `.github/scripts/merge-renovate-pr.sh`
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
