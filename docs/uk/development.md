<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Розробка

## Вимоги

- .NET SDK 10 (див. `global.json`)
- Windows для клієнта. Сервер також працює під Linux і macOS.

## Збірка та тестування

```bash
dotnet build PaCo.slnx
dotnet test
```

Тести включають:

- **Ядро**: Часові правила (квота, часові вікна, додатковий час, коди), коди розблокування (маніпуляція, неправильний день/дитина),
  перевірка підпису, блокування від перебору
- **Сервер/API**: Зв’язування (одноразовий код), прив’язка облікових записів, синхронізація з перевіркою підпису, відхилення чужих дітей та
  неправильних токенів, **розділення даних між клієнтами**
- **Вебінтерфейс із наскрізним шифруванням**: Вхід адміністратора через TOTP → запрошення → пароль + 2FA → створення профілю дитини → правила →
  додатковий час, код розблокування, блокування → усі сторінки. Також блокування облікового запису після невдалих спроб.

Для клієнта Windows також передбачено тест у віртуальній машині (встановлення, перебіг часу, блокування, вихід із системи), див.
`tests/e2e-vm/` (незабаром).

## Запуск сервера локально

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Дані зберігаються в `src/PaCo.Server/paco-data/` (ігнорується git).

## Клієнт

Єдиний `PaCo.exe` з кількома ролями:

| Виклик | Роль |
|---|---|
| `PaCo.exe` | Майстер встановлення (подвійний клік, запитує права адміністратора) |
| `PaCo.exe --service` | Служба Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Агент сесії, запускається службою від імені SYSTEM у дитячій сесії |
| `PaCo.exe --uninstall` | Деінсталяція |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Автоматичне встановлення без нагляду |

Опублікувати як автономний окремий файл (містить середовище виконання .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Збірка Docker робить це автоматично та розміщує файл як `PaCo-Setup.exe` в образі сервера. Під час завантаження
сервер додає адресу сервера та код прив’язки до файлу (`SetupPayload`).

## Переклади

Мовою джерела є німецька. Німецький текст також є ключем (як у gettext):

- Вебсайт: `@T("…")` / `@F("… {0}", x)` у Razor, `Ui.T` / `Ui.F` у C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Клієнт: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Спільні тексти (події, перевірка безпеки, категорії сповіщень, пропозиція допомоги): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Ключові слова сповіщень для кожної мови: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Таблиці підписів розташовані між `// i18n-keys:start <katalog>` та `// i18n-keys:end`.

Клієнт зберігає події із шаблоном та аргументами (`LocText`), щоб вебсайт відображав їх мовою відповідного
батька. Push-повідомлення надходять мовою, яку обрали більшість батьків у сім’ї.

Після зміни або додавання текстів:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` завершується помилкою, якщо мова не перекладає текст, плейсхолдери `{0}` відрізняються або списки ключів застарілі. Нову мову додайте в `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Міграції бази даних

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Таємниці та Git

Після клонування один раз активуйте Secret-Wächter:

```bash
git config core.hooksPath .githooks
```

Хук `.githooks/pre-commit` блокує коміти з:

- бази даних, ключі, сертифікати, файли `.env`, виконувані файли
- типові шаблони секретів (приватні ключі, токени GitHub/AWS, токени DuckDNS, призначення паролів)
- **значення** змінних середовища, назви яких вказані у `.git/secret-envvars.txt` (наприклад, паролі сервера)
- особисті шаблони з `.git/secret-patterns.txt` (ваш домен, ім’я, домашній IP тощо)

Обидва файли `.git/…` знаходяться лише локально і ніколи не коммітяться.
