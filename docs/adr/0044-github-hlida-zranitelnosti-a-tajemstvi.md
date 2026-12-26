# ADR-0044: Zranitelnosti a uniklá tajemství hlídá GitHub

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** odvozený

## Kontext

Repozitář je veřejný ([ADR-0040](0040-verejny-repozitar.md)) a aplikace stojí na cizích balíčcích.
Dependabot aktualizuje verze ([ADR-0027](0027-pripnute-verze-a-dependabot.md)).

## Rozhodnutí

Hlídání zajišťují funkce GitHubu zapnuté v nastavení repozitáře:

- Dependabot upozorňuje na zranitelné a na škodlivé balíčky a na zranitelné otevírá pull request
  s opravou.
- Hledání tajemství prochází repozitář a ochrana při pushi odmítne push, který tajemství nese.
- CodeQL analyzuje všechny jazyky, které v repozitáři podporuje: C#, TypeScript a workflow GitHub
  Actions. Používá výchozí nastavení, bez vlastního workflow.
- Zranitelnost jde nahlásit soukromě přes GitHub.

## Zvažované alternativy

Vlastník alternativu ani důvod neuvedl. Odvozeno:

- Samostatný nástroj nebo vlastní workflow: další závislost, tajemství a údržba.
- Jen týdenní aktualizace Dependabotu: neřeknou, že používaná verze je zranitelná, a kód ani
  tajemství nekontrolují.

## Důsledky

- CodeQL uvádí podporu .NET jen do verze 10. Aplikace běží na .NET 11, takže analýza C# může chyby
  přehlédnout; čistý výsledek neznamená kód bez chyb.
- Ochrana při pushi zná jen tvary tajemství, které GitHub rozpoznává. Skutečná data dál drží jen
  pravidlo a review ([ADR-0040](0040-verejny-repozitar.md)).
- Nastavení není v souborech repozitáře; jeho změnu pull request neukáže.
- Uniklý klíč se mění podle [ADR-0045](0045-vymena-klicu-a-tokenu.md).

## Zdroje

- [dependabot.yml](../../.github/dependabot.yml)
- [Jazyky a frameworky podporované CodeQL](https://codeql.github.com/docs/codeql-overview/supported-languages-and-frameworks/)
- Rozhodnutí vlastníka z 2026-12-26, mimo repozitář
