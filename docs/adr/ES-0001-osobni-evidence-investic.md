# ES-0001: EvilStock je osobní evidence investic bez registrace a správy uživatelů

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Produkt a rozsah
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikaci staví a používá její vlastník pro vlastní majetek: sleduje, jak se majetek vyvíjí
v čase.

## Rozhodnutí

- Aplikace eviduje investice: akcie, fondy, kryptoměny a zaměstnanecké akcie na platformách
  Portu, Trading 212 a Revolut a v peněžence Trezor. Platformy zná předem
  ([SDD-004](../sdd/sdd-004-evidence-investic.md)); nový zdroj je změna kódu.
- Běžné a spořicí účty neeviduje; kdy přibudou, rozhodnuto není.
- Uživatele zakládá jen konfigurace při startu, dokud databáze žádného nemá. Registrace, obnova
  hesla ani správa uživatelů v aplikaci nejsou ([SDD-003](../sdd/sdd-003-prihlaseni.md)).
- Rozhraní je česky, bez vrstvy překladů ([SHR-0001](shared/SHR-0001-jazyk-a-styl-textu.md)).
- Skutečné držení, částky, čísla účtů ani adresy peněženek nejsou v repozitáři, pull requestech,
  issues ani na snímcích.

## Zvažované alternativy

- Hotová identitní služba místo vlastního přihlášení (SDD-003, Rozhodnutí): platí vlastní
  přihlášení ([ES-0034](ES-0034-vlastni-prihlaseni-heslem-a-odhlaseni.md)).
- Zakládání uživatelů v aplikaci: při oddělení dat uživatelů
  ([ES-0012](ES-0012-data-patri-uzivateli.md)) ho vlastník nechal mimo rozsah.

## Důsledky

- Zdroje dat, texty a výchozí hodnoty míří na jednoho vlastníka a jeho platformy.
- Dalšího uživatele aplikace založit neumí, i když data uživatelů odděluje.
- Zapomenuté heslo aplikace neobnoví.
- Jak projekce započítá budoucí přidělení zaměstnaneckých akcií, rozhodnuto není
  ([SDD-009](../sdd/sdd-009-projekce.md)).

## Zdroje

- [SDD-003](../sdd/sdd-003-prihlaseni.md), [SDD-004](../sdd/sdd-004-evidence-investic.md),
  [SDD-009](../sdd/sdd-009-projekce.md)
- PR [#6](https://github.com/vdolek/EvilStock/pull/6),
  [#11](https://github.com/vdolek/EvilStock/pull/11),
  [#323](https://github.com/vdolek/EvilStock/pull/323)
