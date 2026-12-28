# SHR-0003: Větší změna má schválený plán a kresbu, jde řadou pull requestů a opravy patří do původních commitů

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Vlastník čte pull request commit po commitu a zpráva commitu v `master` se skládá ze zpráv commitů
pull requestu.

## Rozhodnutí

- Funkce nebo větší změna začíná plánem se všemi otázkami najednou. Implementace začne po jeho
  schválení. Schválený návrh je plán.
- Plán a implementaci dělají různé modely.
- Vlastník rozhoduje předem o změně uložených dat, při které se data ztratí, o změně přihlášení
  a bezpečnostních hlaviček, o přepsání něčeho, co funguje, a o závislosti mimo [SHR-0036](SHR-0036-vyber-knihoven-nastroju-a-image.md).
- Nová nebo změněná obrazovka se nejdřív nakreslí na plátně mimo repozitář, v desktopové (1440 px)
  i mobilní (390 px) velikosti, a staví se po schválení.
- Práce nad jedno téma, nebo větší, než jde naráz zkontrolovat, končí vždy řadou pull requestů: každý
  stojí nad větví předchozího a vlastník je dostane společně v pořadí slučování.
- Oprava z review se složí do commitu, který opravuje, pushne se s `--force-with-lease` a větve nad
  ní se přeskládají. Vlastní commit má jen oprava, která stojí sama.
- Issue vyplňuje svou šablonu z `.github/ISSUE_TEMPLATE/`.

## Zvažované alternativy

- Opravné commity navrch a slučování do větví výš: platilo dřív. Opravný commit zakrývá, co změna
  je, a dostal by se do zprávy v `master`.
- Jeden velký pull request. Odvozeno: nejde přečíst po částech ani sloučit jen hotový díl.
- Čekat s další částí na sloučení předchozí. Odvozeno: práce by stála na review.
- Implementace bez schváleného plánu. Odvozeno: o tvaru změny by vlastník rozhodoval až nad hotovým
  kódem.
- Kresba až v kódu. Odvozeno: změnit kresbu je levnější než hotovou obrazovku.

## Důsledky

- Změna obrazovky čeká na vlastníka dvakrát: na schválení kresby a na review.
- Plán ani kresbu repozitář nenese.
- Oprava dole v řadě znamená přeskládat všechny větve nad ní. Řada se slučuje odspodu.
- Kdy je změna větší, je na úsudku AI.

## Zdroje

- `.claude/rules/workflow.md`, `.claude/rules/github.md`, `.claude/rules/screens.md` tam, kde jsou
  obrazovky
- Rozhodnutí vlastníka z 2026-12-26 a 2026-12-27, mimo repozitář
