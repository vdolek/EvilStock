# SHR-0011: Čitelný kód má přednost před obranným a testuje se jen to, co hlídá skutečnou chybu

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Testování a kvalita
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `deployed-app`, `typescript`

## Kontext

Kód psaný AI se plnil kontrolami, kterých žádné volání nedosáhlo, a testy vykreslení, které
nezachytily žádnou skutečnou chybu.

## Rozhodnutí

- Nekontroluje se, co vylučují typy: žádná validace argumentů interní funkce ani `try`/`catch`, který
  výjimku jen znovu vyhodí.
- Nález analyzátoru, lintu nebo typové kontroly se opraví, nepotlačí.
- Pomocná funkce smí mít jedno místo volání, když pojmenuje krok nebo výsledek. Obal, který jen
  předává volání dál, nevzniká.
- Nic se nestaví dřív, než to volající potřebuje; odložené značí jednořádkový komentář.
- Oprava bezpečnosti a ztráty dat se dělá vždy. Jinde má přednost nejmenší oprava, například
  odmítnutí akce se zprávou.
- Bezpečnostní funkce (kryptografie, ověření podpisu, čtení vstupu, na kterém stojí bezpečnostní
  rozhodnutí) jsou z oficiálních, široce používaných knihoven.
- Test hlídá vrstvení nebo konvenci, kterou nehlídá analyzátor, bezpečnostní hranici, záruku hostu,
  netriviální logiku, uložená data, nebo opravenou chybu. Změna chování v těchto kategoriích nese
  test.
- Netestuje se markup, třídy CSS, texty, rozložení, průchozí čtení a zápis, mapování DTO ani to, co
  hlídá kompilátor nebo lint.
- Jedno chování se testuje na jedné vrstvě. Uložená data se testují na skutečném enginu nebo jeho
  plné implementaci v paměti, nikdy nad falešnou datovou vrstvou.
- Každá stránka má kouřový test vykreslení pro každý svůj režim a test každé vlastní logiky.
- Playwright testuje jen to, co ukáže až produkční sestavení, v desktopovém i mobilním projektu.
- V .NET test s databází běží na PostgreSQL, test celého hostu přes `WebApplicationFactory`
  a analyzátory při sestavení hlásí nálezy jako chyby.

## Zvažované alternativy

- Žádná funkce pro jediné místo volání: platilo dřív.
- Podrobné testy vykreslení: jejich údržba stála víc, než kolik chyb našly.
- Cíl pokrytí. Odvozeno: testy by nehlídaly pravidlo.

## Důsledky

- Vzácný okrajový případ skončí odmítnutím místo zvláštní větve.
- Část chování záměrně nekryje žádný test.

## Zdroje

- `.claude/rules/code.md`, `.claude/rules/tests.md`
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
