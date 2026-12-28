# ES-0026: Aplikace běží za reverzní proxy a přeposlaným hlavičkám věří jen z její sítě

- **Stav:** Platí
- **Datum rozhodnutí:** 2026-12-07
- **Oblast:** Nasazení a provoz
- **Důvod:** doložený

## Kontext

Kontejner mluví prostým HTTP na portu 8080. TLS ukončuje reverzní proxy, která může běžet na
jiném stroji. Zamykání přihlášení a limity pokusů stojí na adrese klienta
([ES-0034](ES-0034-vlastni-prihlaseni-heslem-a-odhlaseni.md)); tu za proxy nese jen hlavička, kterou může
poslat kdokoli.

## Rozhodnutí

- Chování za proxy řídí tři nastavení hostu: zda je za proxy, ze kterých sítí jí věří a zda sám
  přesměrovává na HTTPS.
- Za proxy host přijímá `X-Forwarded-For` a `X-Forwarded-Proto` jen od adresy z vyjmenovaných
  sítí a bere jen poslední položku. Bez vyjmenovaných sítí se nespustí.
- Vzorový stack publikuje port na všech rozhraních, pro proxy na jiném stroji. Síť proxy je
  jeho povinná proměnná.
- `/health/*` se na HTTPS nepřesměrovává.
- Aplikace odpovídá jen na vyjmenované názvy hostitele.

Podrobnosti nese [deploy/README.md](../../deploy/README.md), Reverzní proxy a Stack Compose.

## Zvažované alternativy

- Port jen na lokálním rozhraní: neplatí; proxy může být na jiném stroji
  ([#4](https://github.com/vdolek/EvilStock/pull/4)).
- Věřit přeposlaným hlavičkám od kohokoli: neplatí; kdo se dostane přímo na port, určil by si
  vlastní adresu i schéma (komentář v `docker-compose.yml`).
- TLS přímo v aplikaci repozitář jako alternativu nezapisuje.

## Důsledky

- Port je dosažitelný prostým HTTP z každé sítě, na které hostitel je. Publikované porty
  Dockeru obcházejí `ufw` i `firewalld`; na proxy je omezí jen pravidlo `DOCKER-USER`
  (#4, Risks).
- Špatně zadaná síť proxy znamená, že aplikace vidí proxy jako klienta; zámek přihlášení
  a limity pokusů pak klienty nerozliší.
- Proxy musí přeposlat původní `Host`, připojit adresu spojení na konec `X-Forwarded-For`
  a přepsat `X-Forwarded-Proto`.

## Zdroje

- [deploy/README.md](../../deploy/README.md), [.claude/rules/api.md](../../.claude/rules/api.md)
- [HostingOptions.cs](../../src/EvilStock.Host/HostingOptions.cs),
  [docker-compose.yml](../../deploy/docker-compose.yml)
- PR [#1](https://github.com/vdolek/EvilStock/pull/1),
  [#4](https://github.com/vdolek/EvilStock/pull/4),
  [#267](https://github.com/vdolek/EvilStock/pull/267)
