# ADR-0036: Každá změna jde pull requestem, který projde code review, a slučuje jen vlastník

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem

## Kontext

Změny píší AI agenti. Vlastník je jediný člověk v projektu a jediný rozhoduje, co se dostane
do `master`. Z `master` vzniká image, který se sám nasazuje
([ADR-0031](0031-automaticke-nasazeni.md)).

## Rozhodnutí

- Do `master` se nepushuje. Práce jde pull requestem z větve.
- Větev `master` chrání nastavení repozitáře: sloučení vyžaduje schválení vlastníka kódu,
  uzavřené konverzace a úspěšnou CI; smazat ji ani přepsat její historii nejde.
- Každá logická jednotka, která stojí sama, je commit a každý commit se hned pushuje.
- Pull request je jedno téma a otevírá se rovnou k review. Tělo vyplňuje šablonu: shrnutí,
  změny, rizika, snímky; každá jazyková část má nejvýš 1500 znaků. Název a popis odpovídají
  diffu.
- Změna chování v kategorii, kterou jmenuje pravidlo testů, nese test
  ([ADR-0024](0024-co-se-testuje.md)). Dokumentace se mění v commitu kódu.
- Změněná obrazovka nese snímky desktopu i mobilu
  ([ADR-0037](0037-overeni-v-bezici-aplikaci.md)).
- Pull request, který mění chování, jde k vlastníkovi až po `/code-review high`, přepracování po
  `/code-review medium` nad vlastním diffem. Ten, který se dotýká přihlášení, oddělení dat
  uživatelů, tajemství, nahraných souborů, vnějšího zdroje, workflow, skriptu, hooku, image nebo
  nasazení, i po `/security-review`. Nálezy se opraví předem a komentář podle šablony zapíše, co review
  změnilo.
- Komentář čeká na odpověď, jen když ho napsal vlastník.
- Na koho pull request čeká, ukazuje štítek
  ([ADR-0042](0042-stitky-stavu-pull-requestu.md)).
- Agent nikdy neslučuje a neuzavírá konverzaci v review. Obojí dělá vlastník.
- Úplnou branou je CI ([ADR-0026](0026-jedna-sada-kontrol.md)).
- Issue vyplňuje svou šablonu.

Pravidla nese [github.md](../../.claude/rules/github.md), citlivé oblasti aplikace
[CLAUDE.md](../../CLAUDE.md); jazyk a styl
[ADR-0039](0039-jazyk-a-styl-textu.md).

## Zvažované alternativy

Repozitář alternativu ani důvod jinde nezapisuje. Důvody potvrdil vlastník:

- Push přímo do `master`: změna by se nasadila dřív, než ji vlastník uvidí.
- Review až u vlastníka: vlastník by četl i chyby, které najde nástroj.
- Slučování agentem po zelené CI: rozhodnutí o tom, co platí, by přešlo z vlastníka na agenta.

Security review pravidlo do [#342](https://github.com/vdolek/EvilStock/pull/342) nevyžadovalo.
Pull requesty, které měnily přihlášení nebo přijímaly cizí soubory, ho přesto uváděly (například
[#6](https://github.com/vdolek/EvilStock/pull/6) a
[#43](https://github.com/vdolek/EvilStock/pull/43)).

## Důsledky

- Nic se nesloučí bez vlastníka; jeho čas určuje, jak rychle se práce dostává do `master`.
- Code review před vlastníkem dělá také agent. Lidské schválení je jedno, vlastníkovo.
- Větší práce se dělí do řady pull requestů, kde každý míří na větev předchozího
  ([ADR-0041](0041-plan-navrh-a-rada-pull-requestu.md)).
- Stopu každé změny nese pull request: popis, rizika, snímky a záznam review.
- Agent nereaguje na komentáře botů; řídí ho jen komentář vlastníka.

## Zdroje

- [.claude/rules/github.md](../../.claude/rules/github.md),
  [.claude/rules/tests.md](../../.claude/rules/tests.md)
- [pull_request_template.md](../../.github/pull_request_template.md),
  [code_review_template.md](../../.github/code_review_template.md),
  [CODEOWNERS](../../.github/CODEOWNERS),
  [ISSUE_TEMPLATE](../../.github/ISSUE_TEMPLATE/)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#6](https://github.com/vdolek/EvilStock/pull/6),
  [#13](https://github.com/vdolek/EvilStock/pull/13),
  [#43](https://github.com/vdolek/EvilStock/pull/43),
  [#125](https://github.com/vdolek/EvilStock/pull/125),
  [#342](https://github.com/vdolek/EvilStock/pull/342),
  [#346](https://github.com/vdolek/EvilStock/pull/346)
