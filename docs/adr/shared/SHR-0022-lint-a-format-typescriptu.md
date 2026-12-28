# SHR-0022: Vlastní TypeScript kontroluje ESLint a Prettier, i v CI

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `typescript`

## Kontext

Kontrola nebyla všude. Kde chyběla, hlídal vlastní soubory TypeScriptu jen překladač.

## Rozhodnutí

- Každý vlastní soubor v projektu s TypeScriptem projde ESLintem s přísnými pravidly podle typů, bez
  varování, a Prettierem. Generovaný kód a knihovny se nekontrolují.
- Konfigurace je `eslint.config.ts` a `.prettierrc.json` v projektu s TypeScriptem; řádek má nejvýš
  120 znaků, řetězce jsou v jednoduchých uvozovkách.
- CI kontrolu spouští před sestavením, v .NET aplikaci krokem `dotnet r app-verify`.
- Nález se opraví v kódu, pravidlo se kvůli němu nevypíná.
- Komentářem v kódu pravidlo vypnout nejde (`noInlineConfig`) a komentáře `@ts-` jsou zakázané.

## Zvažované alternativy

- Jen překladač: platilo dřív. Nenajde nečekaný příslib, zbytečnou podmínku ani rozdílný formát.
- Pravidla jen jako text v instrukcích: co hlídá nástroj, nejde přehlédnout a v instrukcích nezabírá
  místo.
- Jeden nástroj místo dvou. Odvozeno: ESLint a Prettier se už používaly.

## Důsledky

- Kontrola podle typů potřebuje verzi TypeScriptu, kterou podporuje typescript-eslint, proto nejde
  o verzi vždy nejnovější.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
