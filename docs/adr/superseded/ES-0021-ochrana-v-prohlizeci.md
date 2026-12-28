# ES-0021: API je jen pro vlastní origin, přihlášení je výchozí a hlavičky dává jedno místo

- **Stav:** Nahrazeno ES-0035
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

API a frontend podává týž proces ze stejného originu
([ES-0005](../ES-0005-jeden-proces-a-jeden-origin.md)). Přihlášení drží cookies
([ES-0020](ES-0020-vlastni-prihlaseni-heslem.md)), které prohlížeč posílá sám; odpovědi API nesou
držení a ocenění uživatele.

## Rozhodnutí

- API slouží jen vlastnímu originu. CORS není.
- Každý endpoint vyžaduje přihlášeného uživatele. Otevřený je jen ten, který to výslovně říká,
  a jen tam, kde to dovoluje [SDD-003](../../sdd/sdd-003-prihlaseni.md).
- Zápis do API, o kterém prohlížeč říká, že přišel z jiného originu, se odmítne. Je to druhá
  pojistka vedle `SameSite=Strict`.
- Bezpečnostní hlavičky včetně politiky obsahu (CSP) nastavuje jedno místo,
  `SecurityHeadersMiddleware`. Zdroje jsou jen z vlastního originu.
- Odpovědi `/api/**` nesou `Cache-Control: no-store`.
- Tělo požadavku má strop 64 KB; výš ho zvedá jen akce nahrání souboru.
- Mimo Development host posílá HSTS.
- Zmírnit bezpečnostní hlavičku smí agent jen po rozhodnutí vlastníka
  ([SHR-0005](../shared/SHR-0005-instrukce-pro-ai.md)).

Pravidla nese [api.md](../../../.claude/rules/api.md).

## Zvažované alternativy

- CORS pro frontend z jiného originu: odpadá s rozhodnutím o jednom procesu (SDD-001,
  Rozhodnutí).
- Jiné alternativy zapsané nejsou.

## Důsledky

- Cizí web nemůže API volat ani s cookies uživatele; jiný klient než prohlížeč vlastního
  originu se nepředpokládá.
- Odpovědi s držením a oceněním nezůstávají v mezipaměti prohlížeče ani proxy
  ([#89](https://github.com/vdolek/EvilStock/pull/89)).
- Knihovna, která chce písmo, skript nebo spojení odjinud, narazí na CSP
  ([ES-0017](../ES-0017-vlastni-komponenty-a-tmavy-vzhled.md)).
- Komprese odpovědí API se proti útoku BREACH opírá o `SameSite=Strict`
  ([#298](https://github.com/vdolek/EvilStock/pull/298), Risks).
- Hlavičky a CSP hlídají testy hostu a end-to-end testy
  ([SHR-0011](../shared/SHR-0011-kod-a-testy.md)).

## Zdroje

- [.claude/rules/api.md](../../../.claude/rules/api.md), [SDD-003](../../sdd/sdd-003-prihlaseni.md),
  [SDD-001](../../sdd/sdd-001-architektura.md)
- [SecurityHeadersMiddleware.cs](../../../src/EvilStock.Host/SecurityHeadersMiddleware.cs),
  [CrossSiteWriteMiddleware.cs](../../../src/EvilStock.Host/CrossSiteWriteMiddleware.cs),
  [Program.cs](../../../src/EvilStock.Host/Program.cs)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#6](https://github.com/vdolek/EvilStock/pull/6),
  [#89](https://github.com/vdolek/EvilStock/pull/89),
  [#262](https://github.com/vdolek/EvilStock/pull/262),
  [#298](https://github.com/vdolek/EvilStock/pull/298)
