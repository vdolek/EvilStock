# SHR-0018: Aplikace posílají stejné a co nejpřísnější bezpečnostní hlavičky

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`

## Kontext

Každá aplikace měla jinou sadu a proxy v docker-home přepisovala všem `Referrer-Policy` mírnější
hodnotou.

## Rozhodnutí

Každá odpověď aplikace, i chybová, nese:

| Hlavička | Hodnota |
| --- | --- |
| `Content-Security-Policy` | `default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'` |
| `X-Content-Type-Options` | `nosniff` |
| `X-Frame-Options` | `DENY` |
| `Referrer-Policy` | `no-referrer` |
| `Cross-Origin-Opener-Policy` | `same-origin` |
| `Cross-Origin-Resource-Policy` | `same-origin` |
| `Permissions-Policy` | `accelerometer=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), hid=(), idle-detection=(), local-fonts=(), magnetometer=(), microphone=(), midi=(), payment=(), screen-wake-lock=(), serial=(), usb=(), xr-spatial-tracking=()` |

- Zdroj v CSP se rozšíří, jen když aplikace bez něj nefunguje, a jen v dané direktivě. Rozšíření je
  zapsané v ADR frameworku, který ho potřebuje, nebo ve vlastním ADR aplikace.
- V aplikaci s API nesou odpovědi `/api/**` `Cache-Control: no-store`.
- Hlavičky nastavuje aplikace a proxy je nepřepisuje. Jen `Strict-Transport-Security` posílá proxy,
  protože na ní končí TLS.
- V .NET aplikaci je v Developmentu `/scalar` bez těchto hlaviček, protože by ho CSP zablokovala.
- `X-Robots-Tag` k sadě přidává [SHR-0024](SHR-0024-zakaz-vyhledavacu.md).

## Zvažované alternativy

- Hlavičky jen na proxy: aplikace spuštěná bez ní by je neměla a proxy nezná, co aplikace potřebuje.
- HSTS z aplikace: hlavička se týká celého jména hostitele a TLS drží proxy (odvozeno).
- `default-src 'self'`: platilo dřív; nová možnost prohlížeče by byla povolená, aniž o ní kdo rozhodl.
- `Cross-Origin-Embedder-Policy`: chrání jen stránku s oddělenou pamětí, kterou žádná aplikace
  nepoužívá.
- Zákaz dalších funkcí v `Permissions-Policy`: název, který prohlížeč nezná, hlásí jako chybu
  v konzoli. Seznam drží jen názvy, které Chromium zná.

## Důsledky

- Nový druh zdroje stránka nenačte, dokud ho CSP nepovolí. `default-src 'none'` zakazuje i objekty
  a rámce.
- Nasazení bez proxy HSTS nemá.
- O změně hlaviček rozhoduje vlastník předem
  ([SHR-0003](SHR-0003-plan-kresba-a-rada-pull-requestu.md)).

## Zdroje

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
