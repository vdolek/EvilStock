# ADR-0057: Odpovědi API se komprimují; odpověď s tajemstvím ne

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-21
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

Statické soubory frontendu jsou předkomprimované, odpovědi API šly nekomprimované. Komprese přes
HTTPS otevírá útok BREACH: útočník, který vkládá vlastní text do odpovědi s tajemstvím, spouští
požadavky s přihlášením oběti a z délky přenosu tajemství uhádne.

Požadavek z cizího webu přihlášení nenese: cookies jsou `__Host-` a `SameSite=Strict`
([ADR-0051](0051-vlastni-prihlaseni-heslem-a-odhlaseni.md)). Tokeny jdou jen v cookies a klíče
zdrojů se do aplikace jen zapisují, takže žádná odpověď dnes tajemství nenese. Seznam adres
peněženek vrací uživateli i veřejný klíč účtu Bitcoinu; za tajemství se nepovažuje.

## Rozhodnutí

- Odpovědi `/api/**` typu `application/json` a `application/problem+json` se komprimují, Brotli nebo
  gzip, i přes HTTPS.
- Odpověď, která by v těle nesla tajemství, se z komprese vyjme.

## Zvažované alternativy

- Nekomprimovat přes HTTPS: za proxy je HTTPS každý požadavek, komprese by neplatila nikde.

## Důsledky

- Ochrana před BREACH stojí na tom, že cizí web nepošle požadavek s přihlášením.
- Endpoint, který do odpovědi nově dá tajemství, musí kompresi vypnout; nástroj to nehlídá.

## Zdroje

- [Bootstrap.cs](../../src/EvilStock.Host/Bootstrap.cs), [Program.cs](../../src/EvilStock.Host/Program.cs)
- PR [#298](https://github.com/vdolek/EvilStock/pull/298)
