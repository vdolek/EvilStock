# SHR-0035: Knihovny a písma prohlížeče jsou z npm a nic se nenačítá z cizího serveru

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-11-05
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `web-ui`

## Kontext

Knihovny a písma ležely v repozitáři jako kopie. CSP povoluje jen vlastní origin.

## Rozhodnutí

- Knihovny JavaScriptu a písma, které aplikace přidává, jsou balíčky npm v přesných verzích.
  V repozitáři nejsou jejich kopie. Skripty frameworku dodává jeho sestavení.
- Stránka nic nenačítá z cizího serveru, ani z CDN.
- Vlastní skripty pro prohlížeč jsou v přísném TypeScriptu.

## Zvažované alternativy

- Kopie knihoven v repozitáři: platily dřív.
- CDN a písma z cizí služby: CSP povoluje jen vlastní origin.
- JavaScript s typovou kontrolou přes JSDoc: vlastník zvolil TypeScript.

## Důsledky

- Sestavení potřebuje Node.js a přístup k registru npm.
- Novou verzi knihovny přináší pull request na závislost.

## Zdroje

- [MDN: Content-Security-Policy](https://developer.mozilla.org/docs/Web/HTTP/Headers/Content-Security-Policy)
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
