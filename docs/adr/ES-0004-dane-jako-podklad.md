# ES-0004: Daně jsou podklad k přiznání s párováním FIFO po účtech

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-18
- **Oblast:** Produkt a rozsah
- **Důvod:** potvrzený vlastníkem

## Kontext

Prodeje, dividendy, úroky, odměny a přidělení zaměstnaneckých akcií vstupují do přiznání k dani
z příjmů. Podklad potřebuje ke každému prodeji konkrétní nakoupené kusy a dobu jejich držení;
ukazatele aplikace počítají pořizovací cenu váženým průměrem
([ES-0002](ES-0002-koruny-dny-a-vazene-vynosy.md)).

## Rozhodnutí

- Stránka Daně počítá podklad k přiznání za kalendářní rok podle
  [SDD-013](../sdd/sdd-013-dane.md). Je to podklad, ne daňové poradenství.
- Kusy se párují FIFO po účtech. Jinde v aplikaci platí vážený průměr.
- Podklad se počítá při dotazu z evidence
  ([ES-0009](ES-0009-stav-se-pocita-pri-dotazu.md)) a jde stáhnout jako PDF, XLSX a CSV. PDF
  neuvádí jméno.

## Zvažované alternativy

SDD-013, sekce Rozhodnutí, je jmenuje:

- FIFO přes celou evidenci místo po účtech.
- FIFO i mimo Daně místo váženého průměru.
- Jen denní kurz: platí denní i jednotný, výchozí je výhodnější.

Důvody SDD-013 neuvádí; volby potvrdil vlastník při návrhu stránky.

## Důsledky

- Pořizovací cena prodeje na stránce Daně se liší od Přehledu.
- Pravidla sledují zákon o daních z příjmů a tiskopis přiznání; jejich změna je změna SDD-013
  a kódu.
- Exporty přidaly závislosti QuestPDF a ClosedXML.

## Zdroje

- [SDD-013](../sdd/sdd-013-dane.md), [SDD-005](../sdd/sdd-005-ukazatele.md),
  [SDD-012](../sdd/sdd-012-prijmy.md)
- PR [#227](https://github.com/vdolek/EvilStock/pull/227) až
  [#241](https://github.com/vdolek/EvilStock/pull/241),
  [#311](https://github.com/vdolek/EvilStock/pull/311)
