# Produktová vize

Zdroj pravdy o tom, co se z EvilStock staví. Závazný detail návrhu žije v SDD pod
[`docs/sdd/`](../sdd/README.md).

## Co je EvilStock

Osobní aplikace pro sledování majetku v čase: akcie, fondy, kryptoměny a účty. Ke každému dni
odpoví, kolik majetek měl, kolik do něj bylo vloženo a jak se jeho hodnota vyvíjela.

## Investice

- Aplikace sleduje investice na platformách Portu, Trading 212 a Revolut, v peněžence Trezor
  a zaměstnanecké akcie.
- Ke každému dni od první transakce ukáže hodnotu, vklady, výběry, investovanou částku, zisk
  a výnos.
- Totéž ukáže pro jedno portfolio, pro výběr několika i pro vše dohromady.
- Přesun mezi vlastními portfolii celkový zisk nemění.
- Celek je v korunách.
- Aplikace odhadne budoucí hodnotu výběru z jeho historie ve třech scénářích.
- Aplikace srovná výnos výběru s akciovými indexy, Bitcoinem, inflací a spořicím účtem.
- Aplikace ukáže, jak se hodnota výběru dělí podle druhu aktiva, měny, platformy, účtu, štítku,
  portfolia a aktiva, ke dni i v čase.
- Aplikace ukáže, kolik ze zisku za období udělal pohyb kurzů.
- Aplikace ukáže příjmy z dividend, úroků a stakingu po měsících a odhadne je na 12 měsíců.
- Aplikace připraví podklad k daňovému přiznání za rok: prodeje cenných papírů a kryptoaktiv,
  dividendy a úroky ze zahraničí a přidělení zaměstnaneckých akcií.

## Zdroje dat

- Data přicházejí automaticky všude, kde to zdroj umožňuje.
- Kde zdroj nabízí jen export, nahrává se soubor.
- Kde není ani export, zadává se transakce ručně.
- Ceny a kurzy se stahují samy.

## Vizualizace

- Čísla: aktuální hodnota položek i celku.
- Tabulky: položky a jejich historie.
- Grafy: vývoj hodnoty v čase.
- Filtry: výběr položek, druhů majetku a období.

## Soukromí

Repozitář je veřejný. Reálná data — pozice, částky, čísla účtů ani adresy peněženek — do něj
nepatří; příklady a testy jsou syntetické.

## Otevřené otázky

- Jak projekce započítá budoucí přidělení zaměstnaneckých akcií.
- Kdy přibudou běžné a spořicí účty.
