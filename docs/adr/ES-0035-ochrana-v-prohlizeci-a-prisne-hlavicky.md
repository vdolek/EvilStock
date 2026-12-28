# ES-0035: API je jen pro vlastní origin, přihlášení je výchozí a hlavičky dává `SecurityHeadersMiddleware`

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

API a frontend podává týž proces ze stejného originu
([ES-0005](ES-0005-jeden-proces-a-jeden-origin.md)). Přihlášení drží cookies
([ES-0034](ES-0034-vlastni-prihlaseni-heslem-a-odhlaseni.md)), které prohlížeč posílá sám; odpovědi
API nesou držení a ocenění uživatele. Sadu hlaviček určuje
[SHR-0018](shared/SHR-0018-bezpecnostni-hlavicky.md).

## Rozhodnutí

- API slouží jen vlastnímu originu. CORS není.
- Každý endpoint vyžaduje přihlášeného uživatele. Otevřený je jen ten, který to výslovně říká,
  a jen tam, kde to dovoluje [SDD-003](../sdd/sdd-003-prihlaseni.md).
- Zápis do API, o kterém prohlížeč říká, že přišel z jiného originu, se odmítne. Je to druhá
  pojistka vedle `SameSite=Strict`.
- Bezpečnostní hlavičky nastavuje jedno místo, `SecurityHeadersMiddleware`.
- Jediná výjimka v CSP je vložený prvek `<style>`, který tvoří Angular
  ([SHR-0031](shared/SHR-0031-frontend-v-angularu.md)); atribut `style` v HTML zakázaný je. Obrázky
  `data:` povolené nejsou.
- Tělo požadavku má strop 64 KB; výš ho zvedá jen akce nahrání souboru.
- `Strict-Transport-Security` posílá reverzní proxy
  ([ES-0026](ES-0026-reverzni-proxy.md)), ne host.

Pravidla nese [server.md](../../.claude/rules/server.md) a
[api.md](../../.claude/rules/api.md).

## Zvažované alternativy

- CORS pro frontend z jiného originu: odpadá s rozhodnutím o jednom procesu (SDD-001,
  Rozhodnutí).
- HSTS z hostu mimo Development: platilo do 2026-12-27. Platí proxy. Důvod vlastník neuvedl.
  Odvozeno: hlavička se týká celého jména hostitele a TLS drží proxy.
- `default-src 'self'` a obrázky `data:`: platilo do 2026-12-27. Aplikace obrázky `data:` nemá
  a nový druh zdroje má projít rozhodnutím. Odvozeno.

## Důsledky

- Cizí web nemůže API volat ani s cookies uživatele; jiný klient než prohlížeč vlastního
  originu se nepředpokládá.
- Odpovědi s držením a oceněním nezůstávají v mezipaměti prohlížeče ani proxy
  ([#89](https://github.com/vdolek/EvilStock/pull/89)).
- Knihovna nebo šablona, která zapíše atribut `style` do HTML, narazí na CSP; styl nastavený
  skriptem přes `element.style` funguje.
- Kompresi odpovědí API a ochranu před útokem BREACH určuje
  [SHR-0029](shared/SHR-0029-komprese-odpovedi-api.md).

## Zdroje

- [.claude/rules/api.md](../../.claude/rules/api.md), [SDD-003](../sdd/sdd-003-prihlaseni.md),
  [SDD-001](../sdd/sdd-001-architektura.md)
- [SecurityHeadersMiddleware.cs](../../src/EvilStock.Host/SecurityHeadersMiddleware.cs),
  [CrossSiteWriteMiddleware.cs](../../src/EvilStock.Host/CrossSiteWriteMiddleware.cs),
  [Program.cs](../../src/EvilStock.Host/Program.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#6](https://github.com/vdolek/EvilStock/pull/6),
  [#89](https://github.com/vdolek/EvilStock/pull/89),
  [#262](https://github.com/vdolek/EvilStock/pull/262),
  [#298](https://github.com/vdolek/EvilStock/pull/298)
