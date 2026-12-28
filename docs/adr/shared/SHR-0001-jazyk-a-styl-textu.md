# SHR-0001: Dokumentace je česky, kód a historie gitu anglicky, texty na GitHubu dvojjazyčně

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

Texty píše převážně AI a čte je vlastník.

## Rozhodnutí

- Anglicky: kód a konfigurace s komentáři, hlášení skriptů, názvy kroků workflow, instrukce pro AI,
  licence, zprávy commitů a názvy pull requestů a issues.
- Česky: dokumentace, README, ADR a texty rozhraní. Vrstva překladů není.
- Ostatní texty na GitHubu: nejdřív anglicky, pod oddělovačem `---` česky. Česká část popisu začíná
  českým názvem jako nadpisem a každá část má nejvýš 1500 znaků.
- Pull requesty a commity bota na závislosti si nechávají jeho formát.
- Konverzace s AI je v jazyce uživatele.
- Text říká, co platí, nejmenším počtem slov, prostými oznamovacími větami, bez metafor, vaty,
  rekapitulací a převyprávění diffu. Ověření se uvádí výsledkem.
- Důvod se uvádí jen tam, kde by bez něj text mátl. Zdůvodnění změny patří do zprávy commitu,
  zvažované alternativy a dřívější stav do ADR.
- Komentář v kódu má jeden až dva řádky a je jen tam, kde to kód neřekne sám.

Důvod: historie gitu a kód mají být anglicky, texty ke každodennímu čtení i česky pro pohodlí
vlastníka.

## Zvažované alternativy

- Vše anglicky kromě rozhraní: platilo dřív.
- Vše česky včetně commitů: platilo krátce, vlastník ho nahradil.
- Popis pull requestu jako zpráva commitu v `master`: do historie by se dostala i čeština.

## Důsledky

- Popisy a komentáře mají dvojnásobnou délku a obě verze se mění spolu.
- Zpráva commitu v `master` vzniká z názvu pull requestu a zpráv commitů, nebo ji anglicky píše
  workflow. Čeština v ní není.

## Zdroje

- `.claude/rules/writing.md`, `.github/pull_request_template.md`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
