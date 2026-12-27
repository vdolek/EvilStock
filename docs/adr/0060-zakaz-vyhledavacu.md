# ADR-0060: Aplikace zakazuje indexování všem vyhledávačům

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-28
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Produkční web je veřejně dostupný a vyhledávačům nic neříkal. Bez přihlášení je vidět
přihlašovací stránka.

## Rozhodnutí

- Každá odpověď aplikace, i chybová, nese `X-Robots-Tag: noindex, nofollow`.
- Hlavičku dává `SecurityHeadersMiddleware` spolu s bezpečnostními hlavičkami
  ([ADR-0052](0052-ochrana-v-prohlizeci-a-prisne-hlavicky.md)).
- `robots.txt` aplikace nemá a žádná adresa se v něm nezakazuje.
- Platí i pro produkci, dokud vlastník nerozhodne jinak.

## Zvažované alternativy

- `Disallow: /` v `robots.txt`: vyhledávač by stránku nenačetl, hlavičku by nepřečetl a adresu, na
  kterou odkazuje jiný web, by mohl dál uvádět.
- Značka `meta name="robots"`: platí jen pro HTML.

## Důsledky

- Už zaindexovaná adresa zmizí, až ji vyhledávač znovu načte.
- Hlavičku respektují vyhledávače, které pravidla dodržují. Přístup neomezuje.

## Zdroje

- [SecurityHeadersMiddleware.cs](../../src/EvilStock.Host/SecurityHeadersMiddleware.cs)
- [Google: Robots meta tag a X-Robots-Tag](https://developers.google.com/search/docs/crawling-indexing/robots-meta-tag)
- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
