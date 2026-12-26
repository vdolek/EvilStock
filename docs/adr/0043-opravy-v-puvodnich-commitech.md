# ADR-0043: Opravy z review patří do původních commitů a větve nad nimi se přeskládají

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Oprava šla do větve pull requestu navrch a do větví nad ním se slučovala
([ADR-0041](0041-plan-navrh-a-rada-pull-requestu.md)). Zpráva commitu v `master` se skládá
z názvu pull requestu a ze zpráv jeho commitů, takže by nesla i opravné commity.

## Rozhodnutí

- Oprava z review se složí do commitu, který opravuje. Vlastní commit má jen oprava, která
  stojí sama.
- Větve nad opraveným pull requestem se přeskládají, neslučuje se do nich.
- Upravená větev se pushuje s `--force-with-lease`.

Pravidla nese [github.md](../../.claude/rules/github.md).

## Zvažované alternativy

- Opravné commity navrch a sloučení do větví výš: platilo do tohoto rozhodnutí. Opravný commit
  zakrývá, co změna je, a dostal by se do zprávy v `master`.

## Důsledky

- Větev pull requestu mění historii.
- Oprava dole v řadě znamená přeskládat všechny větve nad ní.

## Zdroje

- [.claude/rules/github.md](../../.claude/rules/github.md)
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
