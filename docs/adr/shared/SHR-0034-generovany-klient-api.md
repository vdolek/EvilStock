# SHR-0034: Frontend volá API klientem generovaným při sestavení

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-07-30
- **Oblast:** API a integrace
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `web-api`

## Kontext

Klient a server se nesmějí rozejít v routách, metodách ani tvarech dat.

## Rozhodnutí

- Zdrojem pravdy o API jsou kontrolery a kontraktní DTO.
- Frontend volá API klientem, který se z nich generuje při sestavení.
- Vygenerovaný kód se ručně neupravuje.
- Ručně psaný klient je jen pro to, co generátor neumí, a aplikace to zapíše do svého ADR.

Způsob generování si volí aplikace.

## Zvažované alternativy

- Ručně psaný klient pro celé API: klient a server by se mohli rozejít.

## Důsledky

- Změna API nekompatibilní s frontendem shodí sestavení.
- Tvar kontrolerů musí být takový, aby z něj šel klient vygenerovat.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-28, mimo repozitář
