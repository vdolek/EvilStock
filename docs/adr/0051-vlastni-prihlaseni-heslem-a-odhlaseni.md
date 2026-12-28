# ADR-0051: Přihlášení je vlastní, heslem, a jde ukončit na tomto zařízení i na všech

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-27
- **Oblast:** Bezpečnost a přihlášení
- **Důvod:** potvrzený vlastníkem

## Kontext

Aplikace je dostupná z internetu a drží majetek uživatele. Uživatelů je málo a zná je ten,
kdo aplikaci nasazuje ([ADR-0002](0002-osobni-evidence-investic.md)).

## Rozhodnutí

- Přihlášení je vlastní, e-mailem a heslem. Registrace, obnova hesla ani správa uživatelů
  v aplikaci nejsou.
- Prvního uživatele založí start aplikace z konfigurace, jen když v databázi žádný není.
  Existujícího konfigurace nikdy nepřepíše; heslo se mění jen v aplikaci.
- Heslo se ukládá jako pomalý solený otisk.
- Přihlášení drží krátký přístupový token a obnovovací token, který se při každé obnově
  vymění. Oba jsou v cookies `HttpOnly`, `Secure`, `SameSite=Strict` s předponou `__Host-`.
- Přihlášení vydrží 30 dní od posledního použití, nejdéle 90 dní od zadání hesla. Každé
  zařízení má vlastní; změna hesla ukončí ostatní. Odhlášení ukončí přihlášení jen na
  tomto zařízení; v Nastavení jde ukončit přihlášení na všech.
- Chybná hesla zamykají dvojici e-mail a adresa. Strop na e-mail ze všech adres omezuje hádání
  z mnoha adres; známý prohlížeč ho obejde.

Pravidla a čísla nese [SDD-003](../sdd/sdd-003-prihlaseni.md), nastavení
[deploy/README.md](../../deploy/README.md), Konfigurace.

## Zvažované alternativy

SDD-003, sekce Rozhodnutí, a [ADR-0021](0021-vlastni-prihlaseni-heslem.md):

- Hotová identitní služba: platí vlastní přihlášení. Důvod SDD neuvádí.
- Odhlášení všech zařízení jen změnou hesla: platilo do 2026-12-27.
- Token v úložišti stránky: platí cookie nedostupná skriptu.
- Konfigurace přepisuje heslo: platí jen zakládá; heslo změněné v aplikaci restart nevrátí.
- Zamčení celého účtu: platí e-mail a adresa; cizí pokusy nezamknou uživatele a zamčení
  neprozradí, který e-mail patří uživateli.
- Žádný strop na e-mail: platí strop; hádání z mnoha adres má horní mez.
- Strop platí i pro známý prohlížeč: platí, že ho obejde; kdo zná e-mail, uživatele nezamkne.

## Důsledky

- Zapomenuté heslo aplikace neobnoví; řeší ho ten, kdo má přístup k databázi nebo nasazení.
- Dalšího uživatele nejde založit z aplikace.
- Bezpečnost přihlášení je vlastní kód. Jeho změna prochází vedle code review i security
  review ([ADR-0036](0036-vetev-pull-request-a-review.md)); pull request, který přihlášení
  zavedl, prošel dvěma ([#6](https://github.com/vdolek/EvilStock/pull/6)).
- Podpisový klíč tokenů je tajemství nasazení a všechny instance mají stejný
  ([ADR-0023](0023-tajemstvi-a-klice-zdroju.md)).
- Limity pokusů na adresu počítá každá instance zvlášť; zamčení e-mailu pro adresu je společné
  přes databázi.

## Zdroje

- [SDD-003](../sdd/sdd-003-prihlaseni.md), [deploy/README.md](../../deploy/README.md)
- [AuthCookies.cs](../../src/Api/EvilStock.Api/Auth/AuthCookies.cs),
  [AuthService.cs](../../src/Business/EvilStock.Business/Auth/AuthService.cs),
  [appsettings.json](../../src/EvilStock.Host/appsettings.json)
- Odhlášení ze všech zařízení: rozhodnutí vlastníka z 2026-12-27, mimo repozitář
- PR [#6](https://github.com/vdolek/EvilStock/pull/6),
  [#84](https://github.com/vdolek/EvilStock/pull/84),
  [#305](https://github.com/vdolek/EvilStock/pull/305)
