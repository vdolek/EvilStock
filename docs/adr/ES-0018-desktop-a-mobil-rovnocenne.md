# ES-0018: Desktop a mobil jsou rovnocenné a aplikace je instalovatelná bez offline režimu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem

## Kontext

Vlastník aplikaci používá na počítači i v telefonu. Přehledy jsou tabulky s mnoha sloupci
a grafy.

## Rozhodnutí

- Každá obrazovka je plně použitelná na desktopu i na mobilu; ani jedno není vedlejší.
- Rozvržení se přizpůsobuje v CSS, nikdy větvením v TypeScriptu podle šířky okna.
- Hranice okna je jedna, 40 rem. Vlastní šířku si komponenta zjišťuje dotazem na kontejner.
- Seznam se nikdy neposouvá do strany; řádek se zalomí do více řádků.
- Informaci nikdy nenese jen tooltip nebo najetí myší.
- Na desktopu je navigace v levém panelu, na mobilu v liště u spodního okraje s pěti
  položkami.
- Aplikace se dá nainstalovat jako samostatná aplikace. Offline režim nemá a service worker
  nepoužívá.

Pravidla nese [frontend.md](../../.claude/rules/frontend.md),
[app.md](../../.claude/rules/app.md), Styles, a
[SDD-002](../sdd/sdd-002-vzhled.md), Desktop a mobil.

## Zvažované alternativy

SDD-002, sekce Rozhodnutí:

- Horní lišta na desktopu: platí levý panel; podstránky Analýz, Importu a Nastavení jsou vidět
  najednou.
- Položka mobilní navigace za každou analytickou stránku: platí jedna položka Analýzy; lišta
  zůstává na pěti položkách.
- Obsah přes celé okno: platí strop šířky; na širokém monitoru zůstává obsah uprostřed.

Instalace je proto, aby vlastník mohl aplikaci v telefonu používat jako aplikaci (potvrdil
vlastník). Offline režim jako alternativu repozitář nezapisuje; SDD-002 jen říká, že ho aplikace
nemá.

## Důsledky

- Každá změna obrazovky se ověřuje v obou šířkách: snímky v pull requestu
  ([ES-0030](ES-0030-overeni-v-bezici-aplikaci.md)) a end-to-end testy v desktopovém i mobilním
  projektu ([SHR-0011](shared/SHR-0011-kod-a-testy.md)).
- Široká tabulka potřebuje návrh zalomeného řádku pro mobil.
- Bez spojení se serverem aplikace nefunguje; nic neukládá v zařízení a nová verze se projeví
  při dalším načtení.

## Zdroje

- [.claude/rules/app.md](../../.claude/rules/app.md), [SDD-002](../sdd/sdd-002-vzhled.md),
  [docs/app-icons.md](../app-icons.md)
- [manifest.webmanifest](../../src/App/EvilStock.App/public/manifest.webmanifest)
- PR [#7](https://github.com/vdolek/EvilStock/pull/7),
  [#164](https://github.com/vdolek/EvilStock/pull/164),
  [#197](https://github.com/vdolek/EvilStock/pull/197)
