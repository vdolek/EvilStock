# ES-0039: Fúzi a spin-off zapisuje uživatel a cena i den nabytí přecházejí na nový titul

- **Stav:** Platí
- **Datum rozhodnutí:** 2027-01-02
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Trading 212 posílá fúzi a spin-off jako provedení, ze kterého nejde poznat zaniklý titul ani podíl
pořizovací ceny. Aplikace je neukládala a opravit to nešlo.

## Rozhodnutí

Uživatel událost zapíše ručně. Uloží se jeho zadání a z něj transakce dělení v portfoliích, která
původní titul drží; úprava je smaže a zapíše znovu, smazání je smaže. Fúze přenese celou pořizovací
cenu, spin-off zadaný podíl; zisk se nemění. Nové dávky přebírají den nabytí původních, takže 3 roky
do osvobození běží od jejich nákupu; uživatel to u události může vypnout.

## Zvažované alternativy

Odhadovat událost z provedení: provedení neříká, co zaniklo ani jaký podíl ceny přechází. Fúze jako
výměna aktiv: je to prodej se ziskem a daní. Nové druhy transakcí: předchozí verze aplikace by je
neuměla přečíst.

## Důsledky

Předchozí verze aplikace vidí zapsanou událost jako dělení akcií: kusy sedí, cena zůstane
u původního titulu. Doplatek v hotovosti se nedaní.

## Zdroje

`EvilStock.Domain/Investments/InvestmentLedger.cs`, `EvilStock.Domain/Taxes/TaxLotBook.cs`.
