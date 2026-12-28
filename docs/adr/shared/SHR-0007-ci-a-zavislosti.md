# SHR-0007: CI má nejmenší oprávnění a akce připnuté na commit, závislosti se instalují ze zámku

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** CI, verze a závislosti
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Workflow mají přístup k tokenům a publikují image.

## Rozhodnutí

- CI běží na každém pull requestu bez ohledu na cílovou větev. Publikace image ji volá a sestaví
  image jen po jejím úspěchu.
- U aplikace, která se sestavuje do image, CI pull requestu image navíc sestaví, spustí ho a zeptá
  se aplikace. Běží souběžně, nic nepublikuje a má jen `contents: read`.
- Pull request do `master`, který mění jen `docs/adr/`, projde kontrolou odkazů na ADR a délky
  instrukcí; formát, sestavení, testy a image přeskočí. Pull request do jiné větve projde celou CI,
  protože změna cílové větve nový běh nespustí. Přeskakují se kroky, ne joby ani workflow, takže povinná
  kontrola vždy ohlásí výsledek. Při publikaci image běží CI celá.
- Výchozí oprávnění workflow je `contents: read`. Vyšší má jen job, který ho potřebuje; zápis do
  `packages`, `attestations` a `id-token` jen ten, který publikuje. Token po checkoutu nezůstává.
- Každá akce je připnutá na commit, s verzí v komentáři.
- Verze nástrojů určují soubory repozitáře a CI je bere odtud. Závislosti se instalují ze zámku,
  aby lokální sestavení, CI a image daly totéž. V .NET jsou verze balíčků NuGet na jednom místě,
  v `Directory.Packages.props`.
- Aktualizace závislostí popisuje [SHR-0040](SHR-0040-renovate.md).
- AI smí sama přidat závislost, která je udržovaná a široce používaná. O jiné rozhoduje vlastník
  předem ([SHR-0036](SHR-0036-vyber-knihoven-nastroju-a-image.md)).

## Zvažované alternativy

- Akce připnuté na tag verze: platilo dřív. Odvozeno: tag může její autor přesunout.
- Rozhodnutí vlastníka o každé závislosti: platilo dřív.
- Kroky CI zopakované ve workflow pro image: `master` i vydání by neprošly zaručeně stejnými kroky.
- Vynechat celé workflow filtrem cest: povinná kontrola by zůstala čekat a pull request by nešel
  sloučit.
- Plná CI i pro samotná ADR: platilo dřív, synchronizace společných ADR na ni čekala 9 minut.
- Sestavení image až po sloučení: platilo dřív, chyba základního image se ukázala až na `master`.

## Důsledky

- CI pull requestu spotřebuje o jeden job víc.
- Test, který by četl `docs/adr/`, by na takovém pull requestu neběžel.

## Zdroje

- `.github/workflows/`, `.github/scripts/adr-only.sh`
- Rozhodnutí vlastníka z 2026-12-26 a 2026-12-28, mimo repozitář
