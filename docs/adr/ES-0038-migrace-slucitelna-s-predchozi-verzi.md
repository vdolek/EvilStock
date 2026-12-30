# ES-0038: Migrace je slučitelná s předchozí verzí aplikace

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-31
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace nemá při nasazení vypadnout. Běží proto ve dvou instancích, které se mění po sobě: první
nová instance migruje databázi a předchozí verze nad ní ještě obsluhuje požadavky, dokud se nevymění
i ona. Když nová instance nenaběhne, předchozí verze nad novým schématem zůstane.

## Rozhodnutí

- Předchozí nasazená verze nad schématem po migraci čte i zapisuje bez chyby a nezapíše data, která
  by nová verze četla špatně.
- Změna, která to nesplňuje, se rozdělí do dvou vydání: první přestane starý tvar používat, druhé ho
  odstraní. Pravidla jsou v [data.md](../../.claude/rules/data.md), Migrations.
- Klíče zámků ([ES-0032](ES-0032-enumerace-je-vzdy-nazev.md)) se mezi sousedními verzemi nemění.
- Zpřísňuje to [SHR-0014](shared/SHR-0014-navrat-verze-a-dohled.md), podle kterého migrace slučitelná
  být nemusí. Zbytek SHR-0014 platí.

## Zvažované alternativy

- Migrace bez omezení a jedna instance: platilo dosud, aplikace při nasazení vypadla.
- Podržet požadavky v proxy, dokud nová verze nenaběhne: bez nároků na migrace, stránka se ale
  při nasazení načítá desítky sekund. Vlastník zvolil dvě instance.

## Důsledky

- Odstranění nebo přejmenování sloupce, tabulky nebo hodnoty enumerace trvá dvě vydání.
- Staging dostává každý commit z `master`, takže předchozí verzí je tam předchozí commit.
- Slučitelnost nehlídá žádná automatická kontrola, jen review.

## Zdroje

- [deploy/README.md](../../deploy/README.md), Více instancí
- [ES-0007](ES-0007-stav-jen-v-postgresql.md), [ES-0008](ES-0008-prace-na-pozadi-se-zamkem-v-databazi.md)
- Rozhodnutí vlastníka z 2026-12-30, mimo repozitář
