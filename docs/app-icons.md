# Ikony aplikace

Logo je jediný zdroj: při sestavení z něj vzniká favicon, logo v aplikaci i všechny ikony PWA a Apple.

## Vzhled

- Dlaždice 512 × 512 s diagonálním přechodem zleva nahoře doprava dolů.
- Bílá kresba se zaoblenými konci a spoji; barevný detail uvádí *Tato aplikace*.
- Poloměr rohů je 113 (22 %) v logu a faviconu. Ikony Apple a maskovatelné ikony sahají až do kraje;
  zaobluje je platforma.
- Kresba zabírá asi 72 % dlaždice v logu, faviconu, ikonách Apple a ikonách s účelem `any`, asi 60 %
  v maskovatelných ikonách.
- Maskovatelná ikona 512 px je jednobarevná, stejná jako `background_color` manifestu.

## Rozhodnutí

- **Menší kresba v maskovatelných ikonách.** Launcher Androidu ořízne maskovatelnou ikonu do vlastního
  tvaru a nechá jen kruh o průměru 80 %; větší kresba by se ořízla.
- **Jednobarevná maskovatelná ikona 512 px.** Android kreslí úvodní obrazovku PWA z maskovatelné ikony
  bez masky, na `background_color`. Chrome vybírá ikonu úvodní obrazovky podle ideální velikosti
  128 dp a ikonu launcheru podle 83 dp a bere nejmenší ikonu, která je aspoň tak velká. Maskovatelné
  ikony do 333 px si proto nechávají přechod pro launcher a ta s 512 px je jednobarevná, takže úvodní
  obrazovka ukáže kresbu bez čtverce. Při hustotě pixelů pod asi 2,6× dostane úvodní obrazovka ikonu
  s přechodem a okraj čtverce je slabě vidět.

## Tato aplikace

- Zdroj je `src/App/EvilStock.App/public/icon.svg`; ikony vykresluje `src/App/EvilStock.App/icons.ts`.
- Kresba je trendová čára, tah 2,6 na mřížce 24 jednotek.
- Přechod vede z `#8e6ff8` do `#4b2ec2`; maskovatelná ikona 512 px a `background_color` mají `#6d4fdd`.
