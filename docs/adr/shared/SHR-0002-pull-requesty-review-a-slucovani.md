# SHR-0002: Změna jde pull requestem po review od AI a slučuje ji vlastník

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

Změny píše převážně AI. Co se dostane do `master` a odtud do nasazení, určuje vlastník.

## Rozhodnutí

- Do `master` se nepushuje. Práce jde z větve `claude/` pull requestem na jedno téma.
- Každý logický celek, který stojí sám, je commit a hned se pushuje. Dokumentace se mění v commitu
  toho, co popisuje.
- Pull request se otevírá rovnou k review, tělo vyplňuje šablonu, název a popis odpovídají diffu.
- Lokálně běží jen kontrola změny. Plnou bránou je CI.
- Pull request od AI, který mění chování, i instrukci pro AI, projde před předáním
  `/code-review high`, přepracování nad svým diffem `/code-review medium`. Review změněné instrukce
  odpoví i na to, zda je instrukce potřeba.
- `/security-review` má změna workflow, skriptu, hooku, image, nasazení a tajemství. Repozitář si
  přidá vlastní citlivé oblasti. Řada pull requestů ho má jednou, nad celou řadou.
- Review uplatňuje pravidla tak, jak je pull request zanechá. Komentáře vlastníka a změny, které na ně
  odpovídají, nálezem nejsou.
- Nálezy se opraví předem a komentář podle šablony zapíše, co review změnilo.
- AI neslučuje, neschvaluje a neuzavírá konverzace. Na odpověď čeká jen komentář vlastníka.
- `.github/CODEOWNERS` určuje vlastníka celého repozitáře (`* @vdolek`).
- Ruleset větve `master` žádá schválení vlastníkem kódu, uzavřené konverzace a úspěšnou kontrolu.
  Větev nejde smazat ani přepsat a slučuje se jen metodou squash.
- Schvaluje a slučuje jen vlastník. Výjimky jsou tři. První: pull request, který sama založila
  synchronizace společných ADR, mění jen `docs/adr/shared/` a prošel povinnou kontrolou, se sloučí
  sám.
- Druhá: v aplikacích a ve společném základu se pull request od Renovate s aktualizací, která není
  na hlavní verzi, po úspěšné CI sloučí sám.
- Třetí: docker-home slučuje nové image vlastních aplikací a vybrané aktualizace od Renovate podle
  svých ADR.

## Zvažované alternativy

- Bez výjimky pro synchronizaci: platilo dřív, automaticky se slučovalo jen v docker-home.
- Review až u vlastníka: četl by i chyby, které najde nástroj.
- Slučování AI po zelené CI: o tom, co platí, by nerozhodoval vlastník.
- Přímé commity do `master`: změnu by před sloučením neviděl člověk.
- Security review podle seznamu každého repozitáře zvlášť: společné oblasti v některých chyběly.

## Důsledky

- Čas vlastníka určuje, jak rychle se práce dostává do `master`.
- Review od AI nenahrazuje schválení vlastníkem. Jeho proběhnutí CI nekontroluje, dokládá ho jen
  komentář.
- Vlastní pull request vlastník schválit nemůže, proto ho zakládá jiný účet.
- Podmínky výjimky ověřuje před sloučením synchronizace, ne Ruleset.

## Zdroje

- `.claude/rules/github.md`, `.github/CODEOWNERS`, `.github/code_review_template.md`
- Rozhodnutí vlastníka z 2026-12-26 a 2026-12-28, mimo repozitář
