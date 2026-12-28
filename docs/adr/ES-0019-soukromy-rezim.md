# ES-0019: Soukromý režim částky rozmaže nebo nahradí ukázkovými

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-15
- **Oblast:** Frontend a UI
- **Důvod:** doložený

## Kontext

Aplikace ukazuje majetek uživatele. Má jít otevřít před někým dalším a ukázat, aniž prozradí
skutečné držení ([#189](https://github.com/vdolek/EvilStock/pull/189)).

## Rozhodnutí

- Soukromý režim má tři stavy: Vypnuto, Rozmazat a Upravit.
- Rozmazat rozmaže částky, množství mincí a počty kusů. Procenta, podíly, data a názvy
  zůstávají čitelné.
- Upravit vynásobí částky, množství a počty kusů jedním náhodným číslem od 0,3 do 3, mimo
  rozmezí 0,75 až 1,33. Součty, zisky a procenta proto sedí.
- Číslo se losuje při každém načtení aplikace a při každém zapnutí. Nikam se neukládá a počítá
  se v prohlížeči.
- Zvolený stav je nastavení uživatele a platí na všech jeho zařízeních
  ([ES-0012](ES-0012-data-patri-uzivateli.md)).

Chování nese [SDD-002](../sdd/sdd-002-vzhled.md), Soukromý režim.

## Zvažované alternativy

SDD-002, sekce Rozhodnutí:

- Hodnoty skrýt: platí rozmazat a ukázkové částky jako dva stavy; rozvržení stránky se nemění.
- Jiný násobek pro každé portfolio: platí jeden; poměry mezi portfolii zůstávají skutečné.
- Stav jen v zařízení: platí u uživatele; násobek se neukládá.

## Důsledky

- Režim je ochrana před pohledem na obrazovku. Odpovědi API nesou skutečné hodnoty; úprava se
  děje až v prohlížeči.
- Ceny za kus, procenta a podíly jsou v obou stavech skutečné.
- Každá nová hodnota v rozhraní, která je částkou nebo množstvím, musí nést značku soukromé
  hodnoty; bez ní ji režim neskryje.
- Ruční zápis zaměstnaneckých akcií je ve stavu Upravit zakázaný.

## Zdroje

- [SDD-002](../sdd/sdd-002-vzhled.md)
- PR [#95](https://github.com/vdolek/EvilStock/pull/95),
  [#189](https://github.com/vdolek/EvilStock/pull/189),
  [#328](https://github.com/vdolek/EvilStock/pull/328)
