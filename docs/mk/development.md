<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Развој

## Предуслови

- .NET SDK 10 (погледнете `global.json`)
- Windows за клиентот. Серверот работи и под Linux и macOS.

## Изградба и тестирање

```bash
dotnet build PaCo.slnx
dotnet test
```

Тестовите ги вклучуваат:

- **Јадар**: Временски правила (квота, временски прозорци, дополнително време, кодови), Кодови за отклучување (манипулација, погрешен ден/дете),
  Проверка на потпис, Блокада поради brute-force
- **Сервер/API**: Поврзување (еднократен код), Доделба на сметки, Синхронизација со проверка на потпис, Отфрлање на туѓи деца и
  погрешни токени, **Изолирање на мултитенанти**
- **Крајно до крајно веб сучелие**: Најава на администратор со TOTP → Покана → Лозинка + 2FA → Креирање дете → Правила →
  Дополнително време, Код за отклучување, Блокада → Сите страници. Вклучувајќи и блокада на сметка по неуспешни обиди.

За Windows клиентот дополнително постои VM тест (инсталација, истек на време, блокада, одјава), погледнете
`tests/e2e-vm/` (следи).

## Локално стартување на серверот

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Податоците се чуваат во `src/PaCo.Server/paco-data/` (игнорирано од git).

## Клиент

Единствена `PaCo.exe` со повеќе улоги:

| Повик | Улога |
|---|---|
| `PaCo.exe` | Асистент за инсталација (двоен клик, бара администраторски права) |
| `PaCo.exe --service` | Windows услуга (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Агент на сесија, стартуван од услугата како SYSTEM во сесијата на детето |
| `PaCo.exe --uninstall` | Деинсталација |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Непажљива инсталација |

Објавување како самостојна единечна датотека (содржи .NET runtime):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker build-от го прави ова автоматски и ја става датотеката како `PaCo-Setup.exe` во серверската слика. При преземање,
серверот ја додава адресата на серверот и кодот за поврзување кон датотеката (`SetupPayload`).

## Преводи

Изворниот јазик е германски. Германскиот текст е истовремено клучот (како кај gettext):

- Веб-страница: `@T("…")` / `@F("… {0}", x)` во Razor, `Ui.T` / `Ui.F` во C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Клиент: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Заеднички текстови (настани, безбедносна проверка, категории за аларм, понуда за помош): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Клучни зборови за аларм по јазик: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Табели со ознаки стојат помеѓу `// i18n-keys:start <katalog>` и `// i18n-keys:end`.

Клиентот ги чува настаните со шаблон и аргументи (`LocText`), за да може веб-страницата да ги прикаже на јазикот на
соодветниот родител. Push пораки се испраќаат на јазикот кој го избрале повеќето родители во семејството.

По менување или додавање текстови:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` паѓа ако некој јазик нема преведено некои текст, плейсхолдерите `{0}` се разликуваат или
листите со клучеви се застарени. Нов јазик се додава во `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Миграции на база на податоци

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Тајни и Git

По клонирањето, еднаш активирајте го чуварот на тајни:

```bash
git config core.hooksPath .githooks
```

Hook-от `.githooks/pre-commit` ги блокира commit-овите со:

- Бази на податоци, клучеви, сертификати, `.env` датотеки, Exe датотеки
- Типични шаблони за тајни (приватни клучеви, GitHub-/AWS токени, DuckDNS токен, доделувања на лозинки)
- **Вредностите** на променливите на окружување чии имиња стојат во `.git/secret-envvars.txt` (на пр. серверски лозинки)
- Лични шаблони од `.git/secret-patterns.txt` (ваш домен, име, домашна IP …)

Двете `.git/…` датотеки постојат само локално и никогаш не се commit-уваат.
