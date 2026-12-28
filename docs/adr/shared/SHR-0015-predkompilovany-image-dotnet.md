# SHR-0015: Image .NET aplikace nese předkompilovaný kód

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Nasazení a provoz
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `dotnet`

## Kontext

První požadavky po startu čekaly na překlad kódu za běhu.

## Rozhodnutí

- Host se publikuje s `PublishReadyToRun` pro Alpine (`linux-musl`) a architekturu, pro kterou se
  image sestavuje. Obnova závislostí dostane stejnou platformu jako publikace.
- Vlastnost nastavuje projekt hostu, ne příkaz v `Dockerfile`, a zapíná se jen se zadaným runtime
  identifierem. Build, spuštění ani testy se nemění.
- `TieredPGO` zůstává zapnuté. Vypne ho aplikace, které to měřitelně zrychlí požadavky po startu.
- Image dál používá běhové prostředí ze základního image (`--no-self-contained`).
- Image na Alpine přidává ICU a data časových pásem. Bez ICU je porovnání podle jazyka ordinální.

## Zvažované alternativy

- Překlad jen za běhu: platil dřív.
- Volba `-p:PublishReadyToRun=true` v příkazu: přenese se i na odkazovaný frontend ve WebAssembly
  a jeho publikace skončí chybou NETSDK1095.
- Native AOT: ASP.NET Core MVC ho nepodporuje.
- Self-contained publikace: runtime nese základní image, image by jen narostl.
- `TieredPGO` vypnuté všude: platilo dřív. Profilování může zpomalit náročné požadavky po startu,
  v dlouhém běhu ale kód zrychluje.

## Důsledky

- Image je větší a jeho sestavení trvá déle.
- Image běží jen na architektuře, pro kterou se sestavil.
- Přínos vypnutí `TieredPGO` si aplikace změří před změnou a po ní.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
