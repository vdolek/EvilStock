# ADR-0042: Stav pull requestu agenta nese jeden štítek a udržuje ho workflow

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** odvozený

## Kontext

Změny píší agenti a slučuje je vlastník ([ADR-0036](0036-vetev-pull-request-a-review.md)). Pull
request se otevírá rovnou k review, takže z něj není vidět, jestli na něm agent ještě pracuje,
nebo čeká na vlastníka.

## Rozhodnutí

- Otevřený pull request z větve `claude/*` nese právě jeden štítek stavu:
  - `agent-in-progress`: pracuje na něm agent,
  - `agent-done`: čeká na vlastníka,
  - `waiting-for-agent`: čeká na agenta.
- Issue, na kterém agent pracuje, nese tentýž štítek, dokud nevznikne pull request; pak ho nese
  pull request. Issue, které skončí bez pull requestu, dostane `agent-done`.
- `ci-failed` stojí vedle stavu a říká, že poslední dokončený a nezrušený běh CI neprošel.
- Agent štítek přidává, když práci začíná a když ji končí. Ostatní udržuje workflow
  `pr-state.yml`:

| Událost | Změna |
| --- | --- |
| Pull request se otevře bez štítku stavu | `agent-in-progress` |
| Přibude štítek stavu | zůstane ten, který agent nebo vlastník přidali naposled; `agent-done` ustoupí pozdějšímu `waiting-for-agent` od workflow |
| Přibude komentář se záznamem code review a CI není červené | `agent-done` |
| Vlastník okomentuje pull request, na kterém agent nepracuje | `waiting-for-agent` |
| CI neprojde | `ci-failed` a komentář s odkazem na běh; z `agent-done` se stane `waiting-for-agent` |
| Běh CI se zruší, třeba ho nahradí novější | nic; job, který překročil časový limit, se počítá jako neprošlé CI |
| CI projde | `ci-failed` zmizí |
| Pull request se zavře | zmizí štítek stavu i `ci-failed` |
| Vlastník okomentuje issue s `agent-done` | `waiting-for-agent` |
| Issue se zavře | zmizí štítek stavu |
| Issue, které štítek stavu mělo a agent na něm nepracuje, se znovu otevře | `waiting-for-agent` |

- První štítek dává issue agent nebo vlastník. Issue, které štítek stavu nikdy nemělo, se workflow
  nedotkne.
- Pull requesty Dependabotu štítek stavu nemají, `ci-failed` dostávají. Pull requesty z forků
  nemají žádný.
- Workflow běží na `pull_request`, větev nestahuje a jeho token smí jen zapisovat do pull
  requestů a issues a číst výsledky kontrol.

Pravidlo pro agenta nese [github.md](../../.claude/rules/github.md).

## Zvažované alternativy

- Spouštět workflow na `pull_request_target`, který má právo zápisu i u Dependabotu a forků:
  GitHub ho ve veřejných repozitářích od 2026-12-02 ve výchozím nastavení
  [blokuje](https://github.blog/changelog/2026-12-02-github-actions-will-block-pull-request-target-by-default-in-affected-public-repo/).
- Štítky jen na pull requestech: platilo při zavedení. Vlastník je chce i na issues.
- Koncept (draft) místo štítků: repozitář nezapisuje. Odvozeno: rozliší jen dva stavy a pull
  request se podle pravidla otevírá rovnou k review.
- Štítky jen v rukou agenta: repozitář nezapisuje. Odvozeno: přerušená práce by nechala štítek,
  který neplatí, a komentář vlastníka ani červené CI by se v něm neprojevily.

## Důsledky

- Odvozeno: vlastník v seznamu pull requestů pozná, které čekají na něj.
- Při konfliktu s cílovou větví GitHub události `pull_request` nespouští; štítek se do vyřešení
  konfliktu mění jen ručně.
- Na pull requestu, který zavře Dependabot, zůstane `ci-failed`.
- Komentář vlastníka při `agent-in-progress` štítek nemění; přečte si ho agent, který pracuje.
- Job, který překročil časový limit, GitHub hlásí jako zrušený. Workflow ho pozná podle textu
  poznámky GitHubu; kdyby se text změnil, `ci-failed` po překročení limitu nepřibude.
- Po opravě červeného CI vrací `agent-done` agent, workflow ne.
- U události `pull_request` bere GitHub workflow z větve pull requestu, takže větev tohoto
  repozitáře ho může změnit dřív, než ji vlastník uvidí.
- `waiting-for-agent` agenta nespouští.

## Zdroje

- [pr-state.yml](../../.github/workflows/pr-state.yml),
  [github.md](../../.claude/rules/github.md),
  [code_review_template.md](../../.github/code_review_template.md)
- PR [#343](https://github.com/vdolek/EvilStock/pull/343)
