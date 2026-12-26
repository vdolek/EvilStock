# ADR-0003: Celek se vede v korunách po dnech a výnos se měří dvěma váženými výnosy

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-08
- **Oblast:** Produkt a rozsah
- **Důvod:** doložený

## Kontext

Investice leží na platformách v různých měnách, s vklady a výběry v různé dny a s přesuny mezi
vlastními portfolii. Čísla mají být srovnatelná ke kterémukoli dni a pro libovolný výběr
portfolií.

## Rozhodnutí

Definice nese [SDD-005](../sdd/sdd-005-ukazatele.md); zásady:

- Vše se oceňuje v korunách kurzem ČNB.
- Historie drží jednu závěrečnou cenu aktiva na den; dnešek se oceňuje průběžnou cenou.
  Transakce patří dni pražského času ([SDD-004](../sdd/sdd-004-evidence-investic.md)).
- Investováno jsou vklady minus výběry. Zisk je hodnota minus investováno.
- Výnos se uvádí peněžně vážený i časově vážený.
- Přesun mezi vlastními portfolii přenáší pořizovací cenu a celkový zisk nemění; ve výnosech
  a v zisku za období se bere v tržní ceně dne.
- Pořizovací cena je vážený průměr. Ukazatele daně neodečítají.

## Zvažované alternativy

SDD-005, sekce Rozhodnutí, je jmenuje s důvody:

- Kurz platformy místo kurzu ČNB: platformy by se oceňovaly různě.
- Ceny po hodinách: ukazatele se počítají po dnech.
- Prostý podíl zisku a vkladů: po výběru části peněz nic neříká.
- Součet nákupů jako investovaná částka.
- Přesun ve výnosech v pořizovací ceně: v den přesunu by vznikl skok, který výnosem není.
- FIFO místo váženého průměru: FIFO počítají jen Daně
  ([ADR-0005](0005-dane-jako-podklad.md)).

## Důsledky

- Ukazatele různých platforem jsou srovnatelné a sčítají se.
- Hodnota v korunách nese i pohyb kurzu; jeho díl ukazuje rozklad zisku podle měn (SDD-005).
- Průběh uvnitř dne aplikace neukazuje.
- Vyprázdněné portfolio po přesunu ukazuje jen zisk, který v něm vznikl před přesunem.

## Zdroje

- [SDD-005](../sdd/sdd-005-ukazatele.md), [SDD-004](../sdd/sdd-004-evidence-investic.md),
  [docs/product/vision.md](../product/vision.md)
- PR [#11](https://github.com/vdolek/EvilStock/pull/11),
  [#12](https://github.com/vdolek/EvilStock/pull/12),
  [#14](https://github.com/vdolek/EvilStock/pull/14),
  [#307](https://github.com/vdolek/EvilStock/pull/307),
  [#313](https://github.com/vdolek/EvilStock/pull/313)
