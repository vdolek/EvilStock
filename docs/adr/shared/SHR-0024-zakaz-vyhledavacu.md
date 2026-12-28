# SHR-0024: Aplikace zakazují indexování všem vyhledávačům

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Produkční weby jsou veřejně dostupné a vyhledávačům nic neříkaly. U aplikace bez přihlášení je
veřejná celá, u ostatních přihlašovací stránka.

## Rozhodnutí

- Každá odpověď aplikace, i chybová, nese `X-Robots-Tag: noindex, nofollow`.
- Hlavička stojí u bezpečnostních hlaviček ([SHR-0018](SHR-0018-bezpecnostni-hlavicky.md)): v .NET ji
  dává `SecurityHeadersMiddleware`, jinak nginx v image.
- `robots.txt` aplikace nemá a žádná adresa se v něm nezakazuje.
- Platí i pro produkci, dokud vlastník nerozhodne jinak.

## Zvažované alternativy

- `Disallow: /` v `robots.txt`: vyhledávač by stránku nenačetl, hlavičku by nepřečetl a adresu, na
  kterou odkazuje jiný web, by mohl dál uvádět.
- Značka `meta name="robots"`: platí jen pro HTML.
- Nechat aplikaci bez přihlášení dohledatelnou: vlastník ji zatím ve vyhledávačích nechce.

## Důsledky

- Už zaindexovaná adresa zmizí, až ji vyhledávač znovu načte.
- Hlavičku respektují vyhledávače, které pravidla dodržují. Přístup neomezuje.

## Zdroje

- [Google: Robots meta tag a X-Robots-Tag](https://developers.google.com/search/docs/crawling-indexing/robots-meta-tag)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
