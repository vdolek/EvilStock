# SHR-0029: Odpovědi API se komprimují; odpověď s tajemstvím ne

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-21
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený
- **Platí pro:** `web-api`

## Kontext

Statické soubory frontendu jsou předkomprimované, odpovědi API šly nekomprimované. Komprese přes
HTTPS otevírá útok BREACH: útočník, který vkládá vlastní text do odpovědi s tajemstvím, spouští
požadavky s přihlášením oběti a z délky přenosu tajemství uhádne.

Požadavek z cizího webu přihlášení nenese: přihlašovací cookie jsou `__Host-` a `SameSite=Strict`.

## Rozhodnutí

- Odpovědi `/api/**` typu `application/json` a `application/problem+json` se komprimují, Brotli nebo
  gzip, úroveň `Fastest`, i přes HTTPS.
- Odpověď, která by v těle nesla tajemství, se z komprese vyjme.

## Zvažované alternativy

- Nekomprimovat přes HTTPS: za proxy je HTTPS každý požadavek, komprese by neplatila nikde.

## Důsledky

- Ochrana před BREACH stojí na tom, že cizí web nepošle požadavek s přihlášením. Origin na stejném
  webu (jiná subdoména) cookie posílá u čtení.
- Endpoint, který do odpovědi nově dá tajemství, musí kompresi vypnout; nástroj to nehlídá.
- Komprese stojí procesor serveru.

## Zdroje

- [ASP.NET Core: Response compression](https://learn.microsoft.com/aspnet/core/performance/response-compression)
