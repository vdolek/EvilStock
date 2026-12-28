# SHR-0005: Instrukce pro AI jsou krátká pravidla v repozitáři a mění je jen vlastník

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Práce s AI
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Instrukce určují chování každé další práce AI v repozitáři a zabírají její kontext. Vyjadřují vůli
vlastníka, ne stav kódu.

## Rozhodnutí

- Instrukce cílí jen na Claude Code. `CLAUDE.md` nese mapu a příkazy a načítá se vždy. Pravidla jsou
  v `.claude/rules/` a načítají se vždy, nebo až při čtení souboru z cest v jejich hlavičce.
- Pravidlo říká, co dělat, a končí: bez důvodu, historie a stavu. Žije v jednom souboru.
- Co ukazuje kód, se do instrukcí nepíše. `@path` importy se nepoužívají.
- Instrukce nese příkazy, ne skripty; skript leží vedle ní. Detail potřebný jen občas patří do
  `docs/` nebo README.
- `CLAUDE.md` a `.claude/**` se mění jen na výslovnou žádost vlastníka. Kód, který instrukci
  odporuje, je otázka vlastníkovi, ne důvod instrukci upravit.
- V .NET aplikaci úpravu bez souhlasu odmítne hook. Povolí ji soubor `.claude/allow-meta-edits`,
  který git ignoruje a po úpravě se maže. Kde hook není, platí jen pravidlo.
- Délku omezuje `.claude/instruction-limits.json` a hlídá CI ([SHR-0019](SHR-0019-delka-instrukci.md)).
- Nejasnost je otázka vlastníkovi před prací, které se týká.

## Zvažované alternativy

- AI upravuje instrukce podle toho, co při práci zjistí: popisovaly by stav kódu, ne vůli vlastníka.
- Úpravu hlídá jen review: AI by si pravidlo mohla přizpůsobit právě napsanému kódu.
- Jeden dlouhý soubor nebo pravidla s odůvodněním: instrukce by nebyly krátké.

## Důsledky

- Práce, které se otázka týká, stojí, dokud vlastník neodpoví.
- Hook hlídá jen nástroje pro úpravu souborů, zápis přes shell nezachytí a při nečitelném vstupu
  volání povolí.
- Pravidlo vázané na cesty AI nevidí, dokud neotevře soubor z nich.
- Jiné AI nástroje repozitář nepodporuje.

## Zdroje

- `CLAUDE.md`, `.claude/rules/instructions.md`, `.claude/instruction-limits.json`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
