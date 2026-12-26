# ADR-0002: EvilStock je osobní evidence investic bez registrace a správy uživatelů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Produkt a rozsah
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikaci staví a používá její vlastník pro vlastní majetek. [Vize](../product/vision.md) ji
popisuje jako osobní aplikaci pro sledování majetku v čase.

## Rozhodnutí

- Aplikace eviduje investice: akcie, fondy, kryptoměny a zaměstnanecké akcie na platformách,
  které jmenuje vize. Platformy zná předem ([SDD-004](../sdd/sdd-004-evidence-investic.md));
  nový zdroj je změna kódu.
- Běžné a spořicí účty neeviduje; vize je vede jako otevřenou otázku.
- Uživatele zakládá jen konfigurace při startu, dokud databáze žádného nemá. Registrace, obnova
  hesla ani správa uživatelů v aplikaci nejsou ([SDD-003](../sdd/sdd-003-prihlaseni.md)).
- Rozhraní je česky, bez vrstvy překladů ([ADR-0039](0039-jazyk-a-styl-textu.md)).

## Zvažované alternativy

- Hotová identitní služba místo vlastního přihlášení (SDD-003, Rozhodnutí): platí vlastní
  přihlášení ([ADR-0021](0021-vlastni-prihlaseni-heslem.md)).
- Zakládání uživatelů v aplikaci: při oddělení dat uživatelů
  ([ADR-0013](0013-data-patri-uzivateli.md)) ho vlastník nechal mimo rozsah.

## Důsledky

- Zdroje dat, texty a výchozí hodnoty míří na jednoho vlastníka a jeho platformy.
- Dalšího uživatele aplikace založit neumí, i když data uživatelů odděluje.
- Zapomenuté heslo aplikace neobnoví.

## Zdroje

- [docs/product/vision.md](../product/vision.md)
- [SDD-003](../sdd/sdd-003-prihlaseni.md), [SDD-004](../sdd/sdd-004-evidence-investic.md)
- PR [#6](https://github.com/vdolek/EvilStock/pull/6),
  [#11](https://github.com/vdolek/EvilStock/pull/11),
  [#323](https://github.com/vdolek/EvilStock/pull/323)
