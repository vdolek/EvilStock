# ES-0038: Druh kurzu se pamatuje po letech a rok přidělení určuje nabývací cenu akcií

- **Stav:** Platí
- **Datum rozhodnutí:** 2027-01-02
- **Oblast:** Data
- **Důvod:** potvrzený vlastníkem

## Kontext

Daně převádějí cizí měnu denním, nebo jednotným kurzem ([SDD-013](../sdd/sdd-013-dane.md)). Akcie
od zaměstnavatele se zdaní při přidělení a ta částka je při prodeji jejich nabývací cenou. Kurz
zvolený pro rok prodeje dával jinou částku, takže se rozdíl zdanil dvakrát, nebo vůbec.

## Rozhodnutí

- Druh kurzu zvolený na stránce Daně se ukládá k uživateli a roku. Jinde se nevolí.
- Nabývací cena přidělených akcií prodaných v pozdějším roce se převádí druhem kurzu roku
  přidělení.
- Rok bez volby bere kurz s nižším odhadem daně a pojistného toho roku. Roky se vyhodnocují od
  nejstaršího, takže výpočet nemá cyklus.

## Zvažované alternativy

- Kurz roku prodeje pro všechny nabývací ceny dřív platil i pro přidělené akcie.
- Druhé nastavení kurzu u zdanění přidělení na účtu vlastník zamítl.
- Uložit převedenou částku: ceny a kurzy se mohou doplnit a stav se počítá při dotazu
  ([ES-0009](ES-0009-stav-se-pocita-pri-dotazu.md)).

## Důsledky

- Změna volby dřívějšího roku mění daň pozdějších let.
- Přehled roku s jednotným kurzem může nést nabývací cenu v denním kurzu dřívějšího roku a naopak.
- Bez volby může výsledek výhodnějšího kurzu změnit pozdější import nebo jiná sazba daně; stránka
  na nezvolený rok upozorní.

## Zdroje

- [SDD-013](../sdd/sdd-013-dane.md), [ES-0004](ES-0004-dane-jako-podklad.md)
