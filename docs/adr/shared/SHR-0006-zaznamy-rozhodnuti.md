# SHR-0006: Významná rozhodnutí se zapisují jako ADR se stejnou šablonou a pravidly

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

Část rozhodnutí nebyla nikde zapsaná a ztratila se.

## Rozhodnutí

- Každý repozitář vede ADR v `docs/adr/` podle stejné šablony, pravidel a podoby rejstříku. ADR se
  píše česky.
- Významné je rozhodnutí, které určuje tvar aplikace nebo způsob práce a jehož změna by se dotkla
  víc míst než jednoho souboru. Repozitář může mez upřesnit ve svém ADR.
- Nové nebo změněné významné rozhodnutí má ADR ve stejném pull requestu jako změna a řádek
  v rejstříku.
- ADR zapisuje jedno rozhodnutí, jeho důvod, zvažované alternativy, zdroje a původ důvodu. Jiné
  dokumenty neopisuje, odkazuje na ně. Co není známé, se nevymýšlí.
- Platné ADR říká jen současný stav. Totéž téma má všude stejnou oblast; oblasti popisuje
  `docs/adr/README.md`.
- ADR repozitáře má předponu jeho zkratky, společné ADR předponu `SHR`. Každá řada čísluje od 0001.
  Platná i zrušená ADR mají jednu řadu a číslo se nemění ani znovu nepoužívá.
- Změněné rozhodnutí je nové ADR. Nahrazené nebo zrušené se přesune do `superseded/`, text se nemění,
  hlavička řekne, co platí místo něj, a v rejstříku má vlastní oddíl. Ve Zvažovaných alternativách
  platného ADR o něm zůstane jedna věta. Když nové nahradí jen část, bod se ze staršího odstraní
  a zůstane po něm taková věta. Upřesnění, které rozhodnutí nemění, se zapíše do stávajícího ADR.
- Společné rozhodnutí má jedno ADR. Kopie leží v `docs/adr/shared/`, zrušené v
  `docs/adr/shared/superseded/`, a needitují se.
- Společné ADR má v hlavičce `Platí pro` se štítky. Repozitář má v `docs/adr/tags.json` štítky, které
  odebírá, a dostane každé ADR, které má aspoň jeden z nich:

| Štítek | Pro koho |
| --- | --- |
| `all` | každý repozitář |
| `deployed-app` | aplikace sestavovaná do vlastního image a nasazovaná |
| `typescript` | kód v TypeScriptu |
| `web-ui` | obrazovky v prohlížeči |
| `dotnet` | server v .NET |
| `web-api` | aplikace s vlastním API |
| `react`, `angular`, `blazor` | frontend v daném frameworku |

## Zvažované alternativy

- Každý repozitář má vlastní znění společného rozhodnutí, starší ADR se nepřepisuje a jen odkáže na
  nové: platilo dřív. Znění se rozcházela a platný stav se z nich musel skládat.
- Jen pravidla bez důvodů: důvod se nedal dohledat.
- Důvody v instrukcích pro AI: instrukce je vylučují.
- Jen popisy pull requestů: rozhodnutí učiněná mimo ně by chyběla.
- Přepsat staré ADR a nechat mu datum: nešlo z něj poznat, co platilo dřív.
- Zapisovat i zrušená rozhodnutí zpětně: vlastník chtěl jen platný stav.

## Důsledky

- Společné ADR se mění na jednom místě a kopie se aktualizují.
- Záznamy je třeba udržovat. Zda je rozhodnutí významné, posuzuje autor pull requestu a vlastník při
  review.
- Rejstřík ukazuje stav rozhodnutí; odkud je důvod, říká jen ADR.

## Zdroje

- `docs/adr/README.md`, `docs/adr/0000-sablona.md`, `docs/adr/tags.json`
- Rozhodnutí vlastníka z 2026-12-26, 2026-12-27 a 2026-12-28, mimo repozitář
