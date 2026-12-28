# ADR-0018: Aplikace je jen tmavá, s vlastními tokeny, písmy, grafy a kalendářem

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Frontend a UI
- **Důvod:** doložený

## Kontext

Aplikace ukazuje hlavně čísla, tabulky a grafy. Obrazovky se skládají z vlastních komponent
([SHR-0033](shared/SHR-0033-vlastni-komponenty.md)), knihovny a písma jsou z npm
([SHR-0035](shared/SHR-0035-knihovny-prohlizece-z-npm.md)).

## Rozhodnutí

- Aplikace je jen tmavá, s fialovým akcentem.
- Komponenty jsou v `src/app/ui/`, proměnné vzhledu v `tokens.css`; styl stránky komponenty jen
  rozmístí.
- Písma se dodávají s aplikací.
- Ikony jsou registr cest v kódu; každé tlačítko a položka navigace nese ikonu.
- Tlačítko je atribut na nativním `button` a `a`.
- Apache ECharts pro grafy, cally pro kalendář a `@floating-ui/dom` pro umístění plovoucích prvků
  jsou jen uvnitř komponent aplikace. Stránky znají jen komponentu.

Hodnoty tokenů a výčet komponent nese [SDD-002](../sdd/sdd-002-vzhled.md), pravidla
[frontend.md](../../.claude/rules/frontend.md) a [app.md](../../.claude/rules/app.md).

## Zvažované alternativy

SDD-002, sekce Rozhodnutí:

- Světlé téma nebo obojí: platí jen tmavé. Důvod SDD neuvádí.
- Modrý akcent: platí fialový; nemíchá se se zelenou zisku a červenou ztráty.
- Balíček ikon: platí registr; nese jen ikony, které aplikace používá.
- Vlastní element tlačítka: platí atribut; zůstává nativní chování formuláře a odkazu.
- Vlastní kresba grafu, vlastní kalendář a vlastní výpočet umístění: platí knihovna uvnitř
  komponenty; vzhled zůstává vlastní.

## Důsledky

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
