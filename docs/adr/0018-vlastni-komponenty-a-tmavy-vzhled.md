# ADR-0018: Vzhled stojí na vlastních komponentách nad tokeny a je jen tmavý

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Frontend a UI
- **Důvod:** doložený

## Kontext

Aplikace ukazuje hlavně čísla, tabulky a grafy. Politika obsahu (CSP) dovoluje písma, styly
a skripty jen z vlastního originu ([ADR-0052](0052-ochrana-v-prohlizeci-a-prisne-hlavicky.md)).

## Rozhodnutí

- Knihovna komponent ani stylů se nepoužívá. Obrazovka se skládá z komponent aplikace
  v `src/app/ui/`; styl stránky je jen rozmístí.
- Každá barva a rozměr je proměnná z `tokens.css`; hodnotu přímo nepíše nikdo.
- Aplikace je jen tmavá, s fialovým akcentem.
- Písma se dodávají s aplikací.
- Ikony jsou registr cest v kódu; každé tlačítko a položka navigace nese ikonu.
- Modal je nativní `dialog`, tlačítko atribut na nativním `button` a `a`.
- Knihovna třetí strany smí být jen uvnitř komponenty aplikace: Apache ECharts pro grafy, cally
  pro kalendář, `@floating-ui/dom` pro umístění plovoucích prvků. Stránky znají jen komponentu.

Hodnoty tokenů a výčet komponent nese [SDD-002](../sdd/sdd-002-vzhled.md), pravidla
[frontend.md](../../.claude/rules/frontend.md) a [app.md](../../.claude/rules/app.md).

## Zvažované alternativy

SDD-002, sekce Rozhodnutí:

- Světlé téma nebo obojí: platí jen tmavé. Důvod SDD neuvádí.
- Modrý akcent: platí fialový; nemíchá se se zelenou zisku a červenou ztráty.
- Písma z Google Fonts: platí přibalená; CSP zůstává `font-src 'self'`.
- Balíček ikon: platí registr; nese jen ikony, které aplikace používá.
- Vlastní element tlačítka: platí atribut; zůstává nativní chování formuláře a odkazu.
- Vlastní vrstva modalu: platí nativní `dialog`; fokus a Esc řeší prohlížeč.
- Vlastní kresba grafu, vlastní kalendář a vlastní výpočet umístění: platí knihovna uvnitř
  komponenty; vzhled zůstává vlastní.

Knihovnu komponent jako alternativu repozitář nezapisuje; zakazuje ji pravidlo.

## Důsledky

- Každý nový prvek rozhraní je práce na komponentě; hotový z knihovny vzít nejde.
- Vzhled se mění na jednom místě, v tokenech a komponentách.
- Výměna knihovny grafu nebo kalendáře se dotkne jedné komponenty.
- Světlé téma by znamenalo druhou sadu tokenů a kontrolu kontrastu každé dvojice barev.

## Zdroje

- [SDD-002](../sdd/sdd-002-vzhled.md), [.claude/rules/app.md](../../.claude/rules/app.md),
  [docs/app-icons.md](../app-icons.md)
- [tokens.css](../../src/App/EvilStock.App/src/styles/tokens.css),
  [icons.ts](../../src/App/EvilStock.App/src/app/ui/icon/icons.ts)
- PR [#5](https://github.com/vdolek/EvilStock/pull/5),
  [#19](https://github.com/vdolek/EvilStock/pull/19),
  [#21](https://github.com/vdolek/EvilStock/pull/21),
  [#92](https://github.com/vdolek/EvilStock/pull/92),
  [#127](https://github.com/vdolek/EvilStock/pull/127)
