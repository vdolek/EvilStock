# SHR-0010: Repozitáře aplikací jsou veřejné ke čtení, bez licence k užití a bez skutečných dat

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Dokumentace a pravidla repozitáře
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Vlastník chce mít historii své práce veřejně na GitHubu.

## Rozhodnutí

- Repozitář a jeho image jsou veřejné. Držitelem práv je vlastník.
- Licence nedává právo software spouštět, kopírovat, měnit ani šířit, ani jím trénovat modely.
  Svolení je předchozí a písemné a jde odvolat. Veřejná dostupnost není svolení. Příspěvek zvenčí
  dává držiteli práv výhradní licenci.
- Licence je v `LICENSE.txt` v kořeni repozitáře i v image, v .NET ji nesou
  i metadata sestavení, a README na ni upozorňuje.
- Tajemství a skutečná data v repozitáři, pull requestech, issues ani na snímcích nejsou. Příklady
  jsou smyšlené. Soubory `.env` git ignoruje, tokeny jsou v secrets GitHubu.

## Zvažované alternativy

- Soukromý repozitář: neobsahuje nic tajného.
- Otevřená licence: neví se, že by se zvažovala.

## Důsledky

- Zákaz skutečných dat nehlídá žádný nástroj. Text a snímek se kontrolují před zápisem, protože co
  jednou bylo veřejné, nejde vzít zpět.
- Bezpečnost nesmí stát na utajení kódu.

## Zdroje

- `LICENSE.txt`, `README.md`, `.gitignore`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
