# Produktová vize

Zdroj pravdy o tom, co se z EvilStock staví. Závazný detail návrhu žije v SDD pod
[`docs/sdd/`](../sdd/README.md).

## Co je EvilStock

Osobní aplikace pro sledování majetku v čase: akcie, fondy, kryptoměny a účty. Ke každému dni
odpoví, kolik majetek měl, kolik do něj bylo vloženo a jak se jeho hodnota vyvíjela.

## Investice

- Aplikace sleduje investice na platformách Portu, Trading 212 a Revolut, v peněžence Trezor
  a zaměstnanecké akcie Similarweb u IBI.
- Ke každému dni od první transakce ukáže hodnotu, vklady, výběry, investovanou částku, zisk
  a výnos.
- Totéž ukáže pro jedno portfolio, pro výběr několika i pro vše dohromady.
- Přesun mezi vlastními portfolii celkový zisk nemění.
- Celek je v korunách.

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

Repozitář je soukromý. Reálná data — pozice, částky, čísla účtů ani adresy peněženek — do něj
přesto nepatří; příklady a testy jsou syntetické.

## Otevřené otázky

- Jak se zobrazí jednotlivé akcie, fondy a mince uvnitř portfolia.
- Jak se odhaduje budoucí vývoj včetně budoucích přidělení zaměstnaneckých akcií.
- Zda a jak aplikace počítá daně.
- Kdy přibudou běžné a spořicí účty.
