# SHR-0033: Obrazovka se skládá z vlastních komponent bez cizího vzhledu

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-09-17
- **Oblast:** Frontend a UI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `web-ui`

## Kontext

Vzhled zprvu stál na knihovně komponent a cizím stylopisu. Vlastník nechce, aby aplikace na cizí
knihovně vzhledu závisela, byla jí omezená a musela ji ohýbat.

## Rozhodnutí

- Obrazovka se skládá z vlastních komponent.
- Knihovna, která určuje vzhled komponent, se nepoužívá. Knihovna na rozložení a umístění prvků se
  použít smí.
- Barvy a škála rozměrů jsou proměnné vzhledu.
- Modální okno je nativní `dialog`.
- Knihovna pro jednu věc, třeba graf, je jen uvnitř vlastní komponenty.
- Ikony jsou na jednom místě a jen ty použité.

Vzhled, písma, grafy a výběr data si určuje každá aplikace sama.

## Zvažované alternativy

- Knihovna komponent nebo stylů, i jiná než ta první: zavrženo.
- Jen knihovna na umístění plovoucích prvků: platila dřív. Povolená je i knihovna na rozložení.
- Vlastní vrstva modálního okna: fokus a Esc řeší prohlížeč u nativního `dialog`.

## Důsledky

- Každý nový prvek, jeho stavy a ovládání klávesnicí píše aplikace sama.
- Vzhled se mění v proměnných a komponentách, na jednom místě.
- Výměna knihovny pro jednu věc se dotkne jedné komponenty.
- Funkce patří mezi ty, které umějí [podporované prohlížeče](SHR-0016-podporovane-prohlizece.md).

## Zdroje

- [MDN: `dialog`](https://developer.mozilla.org/docs/Web/HTML/Reference/Elements/dialog)
- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
