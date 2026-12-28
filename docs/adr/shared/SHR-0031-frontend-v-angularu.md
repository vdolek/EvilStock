# SHR-0031: Frontend v Angularu je bez zón se samostatnými komponentami a signály

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Architektura
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `angular`

## Kontext

Frontend je jednostránková aplikace. Angular a jeho režim určil vlastník.

## Rozhodnutí

- Frontend je Angular: samostatné komponenty, bez zón, přísný TypeScript i šablony.
- Stav žije v signálech. Formuláře jsou Signal Forms.
- Stránka patří do složky své oblasti a načítá se líně.
- `any`, `@ts-ignore`, `NgZone` ani vypnutí lintu v souboru se nepoužívají.
- Angular potřebuje v CSP `style-src 'unsafe-inline'` pro prvky `<style>`, které vkládá;
  `style-src-attr 'none'` zůstává.

## Zvažované alternativy

- Jiný framework, zóny nebo reaktivní formuláře: nikde zapsané nejsou; rozhodl vlastník.

## Důsledky

- Starší vzory Angularu (`NgModule`, `zone.js`, reaktivní formuláře) v kódu nejsou; příklad
  psaný pro ně jde převzít jen po úpravě.
- Zakázané importy a zákaz konfigurace lintu v souboru hlídá lint.
- Každá stránka je vlastní balíček a stahuje se, až když se otevře.
- Atribut `style` v HTML CSP blokuje; styl nastavený skriptem přes `element.style` funguje.
- Komponenty jsou [vlastní](SHR-0033-vlastni-komponenty.md) a knihovny přicházejí
  [z npm](SHR-0035-knihovny-prohlizece-z-npm.md).

## Zdroje

- [Angular: Zoneless](https://angular.dev/guide/zoneless)
- [Angular: Signal Forms](https://angular.dev/guide/forms/signals/overview)
- [Angular: Content security policy](https://angular.dev/best-practices/security#content-security-policy)
- Rozhodnutí vlastníka, mimo repozitář
