# SHR-0013: Zranitelnosti hlídá GitHub, klíče se mění jen při úniku nebo vypršení

> Společné ADR. Needituje se tady, mění se ve společném základu.

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-26
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem
- **Platí pro:** `all`

## Kontext

O skenování ani o výměně klíčů rozhodnuto nebylo.

## Rozhodnutí

- Každý repozitář má zapnutá upozornění Dependabotu na zranitelnosti a škodlivé balíčky. Opravy
  otevírá Renovate, v docker-home i v aplikacích; Dependabot security updates jsou vypnuté.
- Veřejný repozitář má navíc hledání tajemství s ochranou při pushi, CodeQL ve výchozím nastavení
  pro všechny jazyky a soukromé hlášení zranitelností.
- Hlídání se zapíná v nastavení repozitáře, vlastní workflow na ně není. Jen docker-home hledá
  tajemství v CI, protože je soukromý. Když Renovate opravu připravit neumí, závislost se řeší
  ručně.
- Klíč, token nebo heslo se mění při podezření na únik a při vypršení. Pravidelný plán výměny není.
- Dokumentace repozitáře má u každého z nich postup výměny a co výměna rozbije. Nový ho dostane ve
  stejném pull requestu a postup se mění spolu s kódem.

## Zvažované alternativy

- Pravidelná výměna klíčů: vlastník ji nechce, stojí práci a někdy výpadek.
- Vlastní nástroj na skenování místo nastavení GitHubu. Odvozeno: další závislost a údržba.
- Jen běžné aktualizace bez upozornění. Odvozeno: neřeknou, že používaná verze je zranitelná.
- Opravy od Dependabotu: platilo dřív v aplikacích.

## Důsledky

- Hledání tajemství od GitHubu a CodeQL jsou v soukromých repozitářích placené, proto tam nejsou.
- CodeQL podporuje .NET jen do verze 10. V kódu pro novější může chybu přehlédnout; hlavní kontrolou
  zůstávají analyzátory při sestavení a review.
- Ochrana při pushi zná jen tvary tajemství, které GitHub rozpoznává.
- Změnu nastavení pull request neukáže.
- Únik, o kterém se neví, ukončí až vypršení; klíč bez vypršení platí dál.
- Postupy se nepoužívají pravidelně a mohou zastarat.

## Zdroje

- [Funkce zabezpečení
  GitHubu](https://docs.github.com/en/code-security/getting-started/github-security-features)
- Rozhodnutí vlastníka z 2026-12-26 a 2026-12-28, mimo repozitář
