# SHR-0004: Stav práce AI na pull requestu a issue nese jeden štítek a udržuje ho workflow

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** odvozený
- **Platí pro:** `all`

## Kontext

Pull request se otevírá rovnou k review, takže z něj není vidět, zda na něm AI ještě pracuje, nebo
čeká na vlastníka.

## Rozhodnutí

- Otevřený pull request z větve `claude/` má právě jeden štítek: `agent-in-progress` (pracuje AI),
  `agent-done` (čeká na vlastníka), nebo `waiting-for-agent` (čeká na AI). Vedle něj stojí
  `ci-failed`: poslední dokončený a nezrušený běh CI selhal.
- AI nastaví `agent-in-progress`, než začne pracovat, a `agent-done` po skončení, nebo
  `waiting-for-agent`, když práce zbývá nebo je CI červené.
- `pr-state.yml` dorovnává ostatní:
  - pull request bez stavu dostane `agent-in-progress`;
  - ze dvou stavů zůstane ten, který AI nebo vlastník přidal naposledy, jen `agent-done` ustoupí
    pozdějšímu `waiting-for-agent` od workflow;
  - záznam review nastaví `agent-done`, pokud není `ci-failed`;
  - komentář nebo review vlastníka nastaví `waiting-for-agent`, pokud na pull requestu AI nepracuje;
    schválení bez textu ne;
  - neúspěšné CI přidá `ci-failed` a komentář s odkazem na běh a změní `agent-done` na
    `waiting-for-agent`; úspěšné `ci-failed` odebere;
  - zavření i sloučení odebere všechny čtyři štítky.
- Zrušený běh CI `ci-failed` nepřidá, překročený časový limit ano.
- Štítek stavu nemají pull requesty botů na závislosti, workflow a z forků. `ci-failed` dostává
  každý pull request z větve tohoto repozitáře.
- Issue, na kterém AI pracuje, nese tentýž štítek, dokud nevznikne pull request. Issue, které skončí
  bez pull requestu, dostane `agent-done`.
- První štítek dává issue AI nebo vlastník. Workflow pak drží jen jeden, po komentáři vlastníka
  přepne `agent-done` na `waiting-for-agent`, při zavření štítek odebere a po znovuotevření nastaví
  `waiting-for-agent`, pokud na něm AI nepracuje. Issue, které štítek nikdy
  nemělo, se nedotkne.
- Workflow má jen `pull-requests: write`, `issues: write` a `checks: read`.
- docker-home má vlastní `pr-state.yml`, který kvůli placeným minutám vynechá zbytečné běhy. Štítky
  v něm znamenají totéž.

## Zvažované alternativy

- Koncept (draft) místo štítků. Odvozeno: rozliší jen dva stavy.
- Štítky jen v rukou AI. Odvozeno: přerušená práce by nechala neplatný štítek a na komentář ani pád
  CI by nereagoval nikdo.
- Štítky jen na pull requestech: platilo dřív. Vlastník je chce i na issues.
- `agent-in-progress` na každém novém issue. Odvozeno: issue bývá jen záznam, na kterém nikdo
  nepracuje.
- `pull_request_target`: běžela by s právem zápisu i pro forky.

## Důsledky

- Překročený časový limit hlásí GitHub také jako zrušení. Workflow ho pozná podle textu poznámky
  GitHubu; kdyby se text změnil, `ci-failed` po něm nepřibude.
- Text od AI workflow pozná podle patičky nebo nadpisu záznamu review, jiný bere jako vlastníkův.
- Při konfliktu s cílovou větví události `pull_request` neběží a štítek se mění ručně.
- Komentáře a výsledky CI zpracuje workflow z `master`, změna této reakce platí až po sloučení.
- Push ani úspěšné CI štítek stavu nemění. Kdo na předaném pull requestu znovu pracuje, přepne ho
  sám.
- `waiting-for-agent` na issue AI nespouští.
- Štítek přidaný workflow nový běh nespustí, takže po souběžných změnách mohou zůstat dva stavy.
- Na pull requestu, který zavře Dependabot, zůstane `ci-failed`.
- U události `pull_request` běží workflow z větve pull requestu, takže ho větev tohoto repozitáře může
  změnit dřív, než ji vlastník uvidí.

## Zdroje

- `.github/workflows/pr-state.yml`, `.claude/rules/github.md`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
