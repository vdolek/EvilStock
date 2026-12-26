# ADR-0010: Ukládají se jen transakce a ceny a stav se počítá při dotazu

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Data
- **Důvod:** doložený

## Kontext

Aplikace odpovídá na hodnotu, vklady a výnos ke kterémukoli dni a pro libovolný výběr portfolií.
Starou transakci i cenu jde opravit a import nahrát znovu.

## Rozhodnutí

- Evidence drží jen transakce a ceny. Množství, hodnota a každý ukazatel se z nich počítají při
  dotazu; nic odvozeného se neukládá
  ([SDD-004](../sdd/sdd-004-evidence-investic.md), Stav).
- Cena dne odvozená z vlastních nákupů a prodejů se také počítá při dotazu
  ([SDD-006](../sdd/sdd-006-zdroje-dat.md), Ceny a kurzy).
- Server výsledky neukládá do mezipaměti.

## Zvažované alternativy

- Ukládat denní stavy (SDD-004, Rozhodnutí): platí počítat, protože pravda je jedna.
- Mezipaměť výsledku nebo předpočtené tabulky: zvažovaly se při zrychlení Přehledu
  2026-12-15. Vlastník zvolil zlevnění výpočtu; to rozhodnutí v repozitáři zapsané není.
- Souběžné načtení cen a transakcí dvěma spojeními: pull request
  [#116](https://github.com/vdolek/EvilStock/pull/116) vlastník zavřel bez sloučení.

## Důsledky

- Oprava staré transakce nebo ceny se projeví v celé historii.
- Každý dotaz čte transakce a ceny a počítá od první transakce; doba odpovědi roste s historií.
  Seznamy přesunů čtou jen přesuny, ceny přesouvaných aktiv a obchody, které je oceňují.
- Frontend ukáže poslední odpověď stránky hned a čerstvou po ní
  ([#250](https://github.com/vdolek/EvilStock/pull/250)).

## Zdroje

- [SDD-004](../sdd/sdd-004-evidence-investic.md), [SDD-006](../sdd/sdd-006-zdroje-dat.md)
- PR [#14](https://github.com/vdolek/EvilStock/pull/14),
  [#88](https://github.com/vdolek/EvilStock/pull/88),
  [#109](https://github.com/vdolek/EvilStock/pull/109) až
  [#115](https://github.com/vdolek/EvilStock/pull/115),
  [#116](https://github.com/vdolek/EvilStock/pull/116),
  [#250](https://github.com/vdolek/EvilStock/pull/250)
