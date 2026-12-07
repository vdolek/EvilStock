# Produktová vize

Zdroj pravdy o tom, co se z EvilStock staví. Závazný detail návrhu žije v SDD pod
[`docs/sdd/`](../sdd/README.md).

## Co je EvilStock

Osobní aplikace pro sledování majetku v čase: akcie, fondy a účty. Pro každou položku drží
historii hodnot a v každém okamžiku odpoví, kolik majetek měl a jak se jeho hodnota vyvíjela.

## Zdroje dat

- Data přicházejí automaticky všude, kde to zdroj umožňuje.
- Kde automatický zdroj není, zadává se hodnota ručně.

## Vizualizace

- Čísla: aktuální hodnota položek i celku.
- Tabulky: položky a jejich historie.
- Grafy: vývoj hodnoty v čase.
- Filtry: výběr položek, druhů majetku a období.

## Soukromí

Repozitář je veřejný. Žádná reálná data — pozice, částky, instituce ani čísla účtů — do něj
nepatří; příklady jsou syntetické.

## Otevřené otázky

- Které zdroje dat se napojí automaticky a jak často se načítají.
- V jaké měně se počítá celek a odkud pochází kurz.
- Jak se zachází s historií před prvním záznamem v aplikaci.
- Kdo aplikaci používá a jak se přihlašuje.
