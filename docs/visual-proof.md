# Vizuální doklad

Pull request, který mění obrazovku, nese snímky každé změněné obrazovky, každý v desktopové
velikosti (1440×900) a v mobilní velikosti (390×844). Obrázky se nikdy nedostanou do diffu: žijí na
osiřelé větvi `docs/images` pod `pull-request/<číslo>/`.

1. Spusťte aplikaci skillem `run-app` a přihlaste se uživatelem ze seedu v
   `appsettings.Development.json`.
2. Pořiďte snímky Chromiem z Playwrightu do jednoho adresáře, na každou obrazovku jeden
   `<obrazovka>-desktop.png` a jeden `<obrazovka>-mobile.png`. Data na nich jsou smyšlená.
3. Otevřete pull request, tělo bez obrázků.
4. Z kořene repozitáře obrázky pushněte a vypište blok snímků:

   ```
   .github/scripts/push-pr-images.sh <číslo> <adresář>
   ```

5. Vypsané řádky vložte beze změny pod `## Screenshots`; nic jiného v té sekci není. Každá adresa
   odpovídá 200 a každý řádek se vykreslí jako obrázek; jinak se tělo zapíše znovu.

Adresy míří na větev `docs/images`, ne na commit. Nový push souboru téhož jména obrázek v popisu
vymění a popis se nemění.
