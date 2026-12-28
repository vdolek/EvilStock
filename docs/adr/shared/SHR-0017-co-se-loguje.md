# SHR-0017: .NET aplikace loguje jeden záznam na požadavek a výsledky, nikdy obsah

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Telemetrie
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `dotnet`

## Kontext

Cesta logů je společná ([SHR-0012](SHR-0012-telemetrie-otlp.md)), jejich obsah a názvy se mezi
aplikacemi lišily. Databázové dotazy v trasách neměly názvy.

## Rozhodnutí

- Trasuje se jen požadavek na API aplikace, běh na pozadí a to, co běží uvnitř nich.
- Požadavek má jeden záznam: trasa, její hodnoty, stav, trvání a uživatel. Když z trasy
  není vidět operace, její cíl nebo uživatel, například u MCP nebo jednorázového odkazu, nese je
  záznam také.
- Business kód loguje jen výsledek, který záznam požadavku neukáže. Založení, změnu ani smazání
  v požadavku neloguje, přihlášení ano, protože jeho požadavek uživatele ještě nezná.
- Krok, který stojí za měření, je vlastní úsek trasy s počty v atributech.
- Úsek databázového dotazu se jmenuje podle operace a první tabulky, například `SELECT Files`, úsek
  odchozího požadavku podle metody, hostitele a cesty.
- Log i trasa včetně atributů s URL nesou identifikátory, nikdy obsah, klíč ani
  osobní údaje kromě ID uživatele a adresy klienta.
- Tělo požadavku ani odpovědi se neloguje.
- Odchozí požadavek nenese kontext trasy.

## Zvažované alternativy

- Logovat založení, změnu a smazání: platilo dřív. Totéž nese záznam požadavku.
- Trvání ve zprávě logu: nahradily ho úseky trasy.
- Trasovat všechno: statické soubory a časté kontroly dávaly stopu na každý dotaz.

## Důsledky

- Z logu je vidět kdo, kdy a co volal, ne co změnil. ID nově založené věci v něm být nemusí.
  Auditní stopu změn dat log nenahrazuje.
- Veřejný kód, například kód měny, je identifikátor a v logu i v trase být smí.
- Hodnoty parametrů databázového dotazu loguje jen běh při vývoji.
- Citlivou část URL maskuje aplikace, která ji zná.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
