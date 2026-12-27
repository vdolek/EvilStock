# ADR-0052: API je jen pro vlastní origin a hlavičky dává jedno místo, co nejpřísnější

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** doložený

## Kontext

API a frontend podává týž proces ze stejného originu
([ADR-0006](0006-jeden-proces-a-jeden-origin.md)). Přihlášení drží cookies
([ADR-0051](0051-vlastni-prihlaseni-heslem-a-odhlaseni.md)), které prohlížeč posílá sám; odpovědi API
nesou držení a ocenění uživatele.

## Rozhodnutí

- API slouží jen vlastnímu originu. CORS není.
- Každý endpoint vyžaduje přihlášeného uživatele. Otevřený je jen ten, který to výslovně říká,
  a jen tam, kde to dovoluje [SDD-003](../sdd/sdd-003-prihlaseni.md).
- Zápis do API, o kterém prohlížeč říká, že přišel z jiného originu, se odmítne. Je to druhá
  pojistka vedle `SameSite=Strict`.
- Bezpečnostní hlavičky včetně politiky obsahu (CSP) nastavuje jedno místo,
  `SecurityHeadersMiddleware`. Nese je každá odpověď, i chybová.
- CSP nic nepovoluje, dokud to direktiva nevyjmenuje, a vyjmenované je jen z vlastního originu.
  Výjimkou je vložený prvek `<style>`, který tvoří Angular; atribut `style` v HTML zakázaný je.
  Obrázky `data:` povolené nejsou.
- Stránku nejde vložit do rámce (`frame-ancestors 'none'`, `X-Frame-Options: DENY`) a cizí
  origin nedostane její okno ani odpovědi (`Cross-Origin-Opener-Policy`
  a `Cross-Origin-Resource-Policy: same-origin`). `Permissions-Policy` vypíná funkce zařízení,
  které aplikace nepoužívá.
- Odpovědi `/api/**` nesou `Cache-Control: no-store`.
- Tělo požadavku má strop 64 KB; výš ho zvedá jen akce nahrání souboru.
- `Strict-Transport-Security` posílá reverzní proxy, která ukončuje TLS
  ([ADR-0030](0030-reverzni-proxy.md)), ne host.
- Zmírnit bezpečnostní hlavičku smí agent jen po rozhodnutí vlastníka
  ([ADR-0035](0035-instrukce-drzi-vlastnik.md)).

Pravidla nese [server.md](../../.claude/rules/server.md) a
[api.md](../../.claude/rules/api.md).

## Zvažované alternativy

- CORS pro frontend z jiného originu: odpadá s rozhodnutím o jednom procesu (SDD-001,
  Rozhodnutí).
- HSTS z hostu mimo Development: platilo do 2026-12-27. Platí proxy. Důvod vlastník neuvedl.
  Odvozeno: hlavička se týká celého jména hostitele a TLS drží proxy.
- `default-src 'self'` a obrázky `data:`: platilo do 2026-12-27. Aplikace obrázky `data:` nemá
  a nový druh zdroje má projít rozhodnutím. Odvozeno.
- Úplné dřívější znění nese [ADR-0022](0022-ochrana-v-prohlizeci.md).
- Jiné alternativy zapsané nejsou.

## Důsledky

- Cizí web nemůže API volat ani s cookies uživatele; jiný klient než prohlížeč vlastního
  originu se nepředpokládá.
- Odpovědi s držením a oceněním nezůstávají v mezipaměti prohlížeče ani proxy
  ([#89](https://github.com/vdolek/EvilStock/pull/89)).
- Knihovna, která chce písmo, skript nebo spojení odjinud, narazí na CSP
  ([ADR-0018](0018-vlastni-komponenty-a-tmavy-vzhled.md)). Totéž platí pro knihovnu nebo
  šablonu, která zapíše atribut `style` do HTML; styl nastavený skriptem přes `element.style`
  funguje.
- Nasazení bez proxy, která HSTS posílá, ho nemá.
- Komprese odpovědí API se proti útoku BREACH opírá o `SameSite=Strict`
  ([#298](https://github.com/vdolek/EvilStock/pull/298), Risks).
- Hlavičky a CSP hlídají testy hostu a end-to-end testy ([ADR-0024](0024-co-se-testuje.md)).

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
