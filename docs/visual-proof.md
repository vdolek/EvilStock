# Snímky v pull requestu

Pull request, který mění obrazovku, nese snímky každé změněné obrazovky v desktopové (1440×900)
a mobilní velikosti (390×844). Data na nich jsou smyšlená. Obrázky nejsou součástí diffu: leží na
osiřelé větvi `docs/images` pod `pull-request/<číslo>/`.

1. Spusťte aplikaci podle skillu `run-app` a naplňte ji smyšlenými daty. Pak ze složky
   `src/App/EvilStock.App` pořiďte snímky, na každou obrazovku `<obrazovka>-desktop.png`
   a `<obrazovka>-mobile.png`:

   ```
   pnpm screenshots <adresa aplikace> <adresář> <obrazovka>=</cesta> [<obrazovka>=</cesta> …]
   ```

   Skript se přihlásí uživatelem ze seedu vývojového nastavení. Když stránka vyhodí chybu nebo
   skončí na jiné cestě, vypíše ji a selže; nejdřív se opraví obrazovka. Snímek stavu, který
   vznikne až po kliknutí, například otevřeného okna, se pořizuje ručně ve stejných velikostech
   a pod stejně tvořeným názvem.
2. Otevřete pull request, tělo zatím bez obrázků.
3. Z kořene repozitáře obrázky pushněte a vypište blok snímků:

   ```
   .github/scripts/push-pr-images.sh <číslo> <adresář>
   ```

4. Vypsané řádky vložte beze změny pod `## Screenshots` v anglické části těla; nic jiného v tom
   oddílu není a v české části se obrázky neopakují.
5. Každá adresa vrací 200 a každý řádek se vykreslí jako obrázek; jinak se tělo zapíše znovu.

Adresy míří na větev `docs/images`, ne na commit. Nový push souboru téhož jména obrázek v popisu
vymění.
