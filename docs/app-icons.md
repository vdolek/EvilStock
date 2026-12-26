# Ikony aplikace

## Zdroj

`src/App/EvilStock.App/public/icon.svg` je logo a jediný zdroj. Favicon, logo v aplikaci a každá ikona PWA
a Apple vzniká z něj; `src/App/EvilStock.App/icons.ts` je vykresluje při sestavení.

## Vzhled

- Dlaždice 512 × 512 s diagonálním přechodem z `#8e6ff8` (vlevo nahoře) do `#4b2ec2` (vpravo dole).
- Maskovatelná ikona 512 px a `background_color` manifestu mají `#6d4fdd`.
- Bílý obrázek se zaoblenými konci a spoji: trendová čára, tah 2,6 na mřížce 24 jednotek.
- Poloměr rohu 113 (22 %) v logu a faviconu. Ikony Apple a maskovatelné ikony jsou přes celou
  plochu; zaobluje je platforma.
- Rámec obrázku zabírá asi 72 % dlaždice v logu, faviconu, ikonách Apple a ikonách s účelem `any`
  a asi 60 % v maskovatelných ikonách.

## Rozhodnutí

- **Menší obrázek v maskovatelných ikonách.** Launcher Androidu ořízne maskovatelnou ikonu do
  vlastního tvaru a nechá jen kruh o průměru 80 %; větší obrázek by ořízl.
- **Plochá maskovatelná ikona 512 px.** Android kreslí úvodní obrazovku PWA z maskovatelné ikony bez
  masky, na `background_color`. Chrome vybírá ikonu úvodní obrazovky podle ideální velikosti 128 dp
  a ikonu launcheru podle 83 dp a bere nejmenší ikonu, která je aspoň tak velká. Maskovatelné ikony
  do 333 px si proto nechávají přechod pro launcher a ikona 512 px je plochá v `background_color`,
  takže úvodní obrazovka ukáže obrázek bez čtverce. Pod hustotou pixelů asi 2,6× dostane úvodní
  obrazovka ikonu s přechodem a hrana jejího čtverce je slabě vidět.
