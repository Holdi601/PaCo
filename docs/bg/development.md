<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Разработка

## Предварителни изисквания

- .NET SDK 10 (вижте `global.json`)
- Windows за клиента. Сървърът работи и под Linux и macOS.

## Компилиране и тестване

```bash
dotnet build PaCo.slnx
dotnet test
```

Тестовете включват:

- **Ядро**: Времеви правила (квоти, времеви прозорци, допълнително време, кодове), Кодове за отключване (манипулация, грешен ден/дете),
  Проверка на подпис, Блокиране при brute-force
- **Сървър/API**: Свързване (еднократен код), Съпоставяне на акаунти, Синхронизация с проверка на подпис, Отхвърляне на чужди деца и
  невалидни токени, **Разделяне на мандантите**
- **Уеб интерфейс край до край**: Администраторски вход с TOTP → Покана → Парола + 2FA → Създаване на дете → Правила →
  Допълнително време, Код за отключване, Блокировка → всички страници. Включително блокиране на акаунт след неуспешни опити.

За Windows клиента има допълнителен VM тест (инсталация, изтичане на време, блокировка, деинсталиране), вижте
`tests/e2e-vm/` (следва).

## Стартиране на сървъра локално

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Данните се съхраняват в `src/PaCo.Server/paco-data/` (игнорирани от git).

## Клиент

Единствен `PaCo.exe` с няколко роли:

| Извикване | Роля |
|---|---|
| `PaCo.exe` | Асистент за инсталация (двоен клик, изисква администраторски права) |
| `PaCo.exe --service` | Windows услуга (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Агент на сесията, стартиран от услугата като SYSTEM в детската сесия |
| `PaCo.exe --uninstall` | Деинсталация |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Автоматична инсталация |

Публикуване като самостоятелен еднофайлов (включва .NET runtime):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker build-ът прави това автоматично и поставя файла като `PaCo-Setup.exe` в сървърния имидж. При изтеглянето
сървърът добавя адрес на сървъра и код за свързване към файла (`SetupPayload`).

## Преводи

Езикът на изходния текст е немски. Немският текст е същевременно ключът (както при gettext):

- Уебсайт: `@T("…")` / `@F("… {0}", x)` в Razor, `Ui.T` / `Ui.F` в C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Клиент: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Общи текстове (събития, проверка на сигурността, категории за аларми, предложение за помощ): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Ключови думи за аларми по език: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Таблици с етикети се намират между `// i18n-keys:start <katalog>` и `// i18n-keys:end`.

Клиентът съхранява събитията с шаблон и аргументи (`LocText`), така че уебсайтът да ги показва на езика на
съответния родител. Push съобщенията се изпращат на езика, който повечето родители в семейството са избрали.

След промяна или добавяне на текстове:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` ще се провали, ако някой език не преведе текст, плейсхолдерите `{0}` се различават или списъците с ключове
са остарели. Нов език трябва да бъде добавен в `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Миграции на базата данни

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Тайни и Git

След клонирането активирайте веднъж пазителя на тайни:

```bash
git config core.hooksPath .githooks
```

Hook-ът `.githooks/pre-commit` блокира комити с:

- Бази данни, ключове, сертификати, `.env` файлове, Exe файлове
- Типични модели за тайни (частни ключове, GitHub-/AWS токени, DuckDNS токен, присвоявания на пароли)
- **Стойностите** на променливи на средата, чиито имена са в `.git/secret-envvars.txt` (напр. сървърни пароли)
- Лични модели от `.git/secret-patterns.txt` (собствен домейн, име, домашен IP …)

Двата файла `.git/…` съществуват само локално и никога не се комитват.
