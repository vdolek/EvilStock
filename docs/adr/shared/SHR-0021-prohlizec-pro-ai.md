# SHR-0021: AI zkouší v prohlížeči přes rozšíření Claude in Chrome

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

AI má k prohlížeči dvě cesty: rozšíření v Chromu vlastníka a prohlížeč zabudovaný v aplikaci Claude.
Zabudovaný vlastníkovi spolehlivě nefunguje a volbu musel pokaždé upřesnit.

## Rozhodnutí

- Cokoli AI zkouší ručně v prohlížeči, tedy běžící aplikaci, produkci, Seq nebo jiný web, jde přes
  rozšíření Claude in Chrome.
- Když rozšíření není dostupné, AI to řekne a tu část nechá nevyzkoušenou.
- Automatických testů v prohlížeči a snímků do pull requestu se pravidlo netýká.
- Pravidlo pro AI je v `.claude/rules/browser.md`.

## Zvažované alternativy

- Zabudovaný prohlížeč jako výchozí nebo náhradní: vlastníkovi spolehlivě nefunguje.

## Důsledky

- Rozšíření pracuje v Chromu vlastníka, s jeho přihlášením, a potřebuje, aby Chrome běžel.
- Ve vzdáleném prostředí bez rozšíření zůstane ruční zkouška neudělaná.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
