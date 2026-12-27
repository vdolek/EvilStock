# Snímky v pull requestu

Pull request, který mění obrazovku, nese snímky každé změněné obrazovky před změnou a po ní,
v desktopové (1440×900) a mobilní velikosti (390×844). Data na nich jsou smyšlená. Obrázky nejsou
součástí diffu: leží na osiřelé větvi `docs/images` pod `pull-request/<číslo>/`.

1. Spusťte aplikaci z větve, na které pull request stojí, a pořiďte snímky do `<adresář>/before`, na
   každou obrazovku `<obrazovka>-desktop.png` a `<obrazovka>-mobile.png`. Příkazy uvádí `CLAUDE.md`
   nebo skill `run-app`.
2. Totéž z větve pull requestu do `<adresář>/after`, se stejnými názvy a daty. Když stránka vyhodí
   chybu, nejdřív se opraví obrazovka. Nová obrazovka je jen v `after`, zrušená jen v `before`.
3. Otevřete pull request, tělo zatím bez obrázků.
4. Z kořene repozitáře obrázky pushněte a vypište tabulku:

   ```
   .github/scripts/push-pr-images.sh <číslo> <adresář>
   ```

5. Vypsanou tabulku vložte beze změny pod `## Screenshots / Snímky` na konec těla, za českou část.
   Vlevo je stav před, vpravo po, u každé obrazovky nejdřív desktop a pod ním mobil. Zmenšenina vede
   na snímek v plné velikosti, chybějící strana má pomlčku.
6. Každá adresa vrací 200 a každý snímek se vykreslí; jinak se tělo zapíše znovu.

Adresy míří na větev `docs/images`, ne na commit. Nový push souboru téhož jména obrázek v popisu
vymění.
