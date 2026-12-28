# SHR-0020: S enumerací se vždy pracuje jako s textem

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `dotnet`

## Kontext

Výslovné číslo u hodnot enumerace se vyžadovalo jen někde. Enumerace se přitom ukládá jako typ
PostgreSQL a v API se posílá jménem, takže číslo nikde nerozhoduje.

## Rozhodnutí

- V databázi je enumerace typ `enum` PostgreSQL, v `jsonb` a v API jméno hodnoty.
- API čte enumeraci standardní cestou frameworku: `JsonStringEnumConverter` bez čísel v JSON
  a výchozí vazbou v adrese. Vlastní převodník ani vazba se nepíše.
- Neznámá hodnota a číslo v těle jsou chybný požadavek.
- Číselná hodnota enumerace se neukládá ani neposílá, neindexuje se jí a neodvozuje se z ní klíč.
  Pořadí deklarace smí určit jen to, jak se hodnoty řadí.
- Výslovná čísla se nevyžadují, pravidlo RCS1161 je vypnuté.

## Zvažované alternativy

- Výslovná čísla všude: chrání uložená čísla před přeskládáním hodnot. Žádná se neukládají.
- Vlastní převodník a vazba, které berou jen přesné jméno jedné hodnoty: vlastník je odmítl, jde
  o běžnou věc, na kterou stačí framework.

## Důsledky

- Hodnota je čitelná v databázi i v JSON a přeřazení členu nezmění uložená data.
- Pořadí členů určuje pořadí hodnot typu `enum` v databázi.
- Přejmenování hodnoty mění uložená data i API; potřebuje migraci a úpravu klienta.
- API přijme jméno i s jinou velikostí písmen a seznam jmen oddělených čárkou, který se spojí v jinou
  hodnotu. V adrese přijme i číslo existující hodnoty.

## Zdroje

- Rozhodnutí vlastníka z 2026-12-27, mimo repozitář
