# Critical Crust

## Опис

Critical Crust — backend-додаток для обліку інгредієнтів і замовлень пекарні. У системі зберігаються клієнти, каталог інгредієнтів (з категоріями, одиницями виміру, ціною та розміром пачки), замовлення інгредієнтів цілими пачками, а також рецепти зі складом і смаковими характеристиками.

Проєкт виконано як курсову роботу з баз даних: нормалізована схема PostgreSQL (3НФ), транзакційні сценарії створення, зміни й видалення сутностей, прості та аналітичні SQL-запити, інтеграційні тести та запуск через Docker Compose.

## Команда

| Учасник | Зона відповідальності |
| --- | --- |
| Брагар Артем Сергійович (A) | Клієнти та замовлення: створення замовлення, зміна статусу, видалення, запити, аналітика за клієнтами; Dockerfile і README |
| Пащенко Артур Артемович (B) | Каталог інгредієнтів: інгредієнти, категорії, одиниці виміру; тестова інфраструктура; `docs/schema.md` |
| Сем'яністий Антон Генадійович (C) | Рецепти та смаки; власні винятки; демо-дані; `docs/queries.md`; `CONTRIBUTIONS.md` |

Детальний внесок кожного описаний у [CONTRIBUTIONS.md](CONTRIBUTIONS.md).

## Технологічний стек

- Мова: C# / .NET 10
- ORM: Entity Framework Core 10 (провайдер Npgsql), міграції code-first
- База даних: PostgreSQL 17.5
- Контейнеризація: Docker Compose (PostgreSQL, pgAdmin 4, контейнер додатка)
- Фреймворк тестування: xUnit (інтеграційні тести працюють із реальною PostgreSQL)

## Налаштування

### Що потрібно встановити

- Git
- Docker Desktop (запущений)
- .NET 10 SDK (потрібен лише для локального запуску без Docker)
- `dotnet-ef` версії 10.x (лише для роботи з міграціями вручну):

```powershell
dotnet tool install --global dotnet-ef --version 10.*
```

### Кроки

1. Клонуйте репозиторій і перейдіть у гілку `develop`:

```powershell
git clone https://github.com/BragarArtem/CourseWork
cd CriticalCrust
git checkout develop
```

2. Створіть файл `.env` на основі прикладу й впишіть свої значення (файл `.env` не потрапляє в Git):

```powershell
copy .env.example .env
```

У `.env` задаються три змінні: `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`.

## Запуск додатка

### Через Docker (рекомендовано)

```powershell
docker-compose up --build
```

Команда піднімає PostgreSQL, pgAdmin і контейнер додатка. Додаток чекає, поки база стане готовою (`healthcheck`), сам застосовує міграції та виводить `base is up to date`, після чого завершується з кодом 0. Це нормально: він виконав свою роботу.

Окремо перевірити стан бази:

```powershell
docker ps
```

Біля `criticalcrust-postgres-1` має бути статус `(healthy)`.

> Рядок `Cannot load library libgssapi_krb5.so.2` у виводі контейнера — це попередження драйвера Npgsql про відсутню бібліотеку Kerberos. Вхід виконується за паролем, тому воно безпечне.

### Локально (без контейнера додатка)

1. Підніміть лише базу:

```powershell
docker-compose up -d postgres
```

2. Задайте змінні середовища у вікні PowerShell, звідки запускатимете додаток (значення з вашого `.env`):

```powershell
$env:POSTGRES_DB = "crust"
$env:POSTGRES_USER = "postgres"
$env:POSTGRES_PASSWORD = "<ваш пароль>"
```

Щоб не задавати їх щоразу, можна зберегти постійно командою `setx` (діє в нових вікнах):

```powershell
setx POSTGRES_DB "crust"
setx POSTGRES_USER "postgres"
setx POSTGRES_PASSWORD "<ваш пароль>"
```

3. Запустіть додаток (міграції застосуються автоматично):

```powershell
dotnet run
```

Змінна `POSTGRES_HOST` за замовчуванням дорівнює `localhost`. У контейнері вона задається в `docker-compose.yml` як `postgres`.

### Міграції вручну

```powershell
dotnet ef migrations list
dotnet ef database update
```

Команди виконуються у вікні, де задані змінні середовища.

### pgAdmin

Відкрийте `http://localhost:8080`. Дані для входу задані в `docker-compose.yml`. Щоб підключитися до бази, створіть сервер із такими параметрами: Host `postgres` (назва сервісу, не `localhost`), Port `5432`, база й користувач із `.env`.

## Запуск тестів

Тестовий проєкт лежить у `test/CriticalCrust.Tests` і складається з двох частин:

- `Unit/` — модульні тести без бази даних (правила переходів статусів);
- `Integration/` — інтеграційні тести сценаріїв із реальною PostgreSQL.

### Перед запуском

1. Контейнер бази має працювати: `docker-compose up -d postgres`.
2. У вікні PowerShell мають бути задані змінні `POSTGRES_USER` і `POSTGRES_PASSWORD` (див. розділ «Налаштування»). Змінну `POSTGRES_DB` тести підставляють самі: вони працюють в окремій базі `crust_test`, яку створюють і наповнюють міграціями автоматично. Робоча база `crust` не зачіпається.

### Запустити всі тести

```powershell
dotnet test test/CriticalCrust.Tests
```

### Запустити окремий тестовий клас або файл

```powershell
dotnet test test/CriticalCrust.Tests --filter "FullyQualifiedName~CreateOrderTests"
```

### Покриття коду

```powershell
dotnet test test/CriticalCrust.Tests --collect:"XPlat Code Coverage"
dotnet tool install --global dotnet-reportgenerator-globaltool
reportgenerator -reports:"test\CriticalCrust.Tests\TestResults\*\coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:TextSummary -classfilters:"+OrderService;+OrderStatusRules"
Get-Content coveragereport\Summary.txt
```

### Особливості

- Тести виконуються послідовно (`DisableTestParallelization`), бо всі діляться однією тестовою базою. Перед кожним тестом `DbFixture.Reset()` очищає всі таблиці командою `TRUNCATE ... RESTART IDENTITY CASCADE`.
- Явні транзакції в сервісах виключають відкат транзакції самого тесту, тому ізоляція досягається очищенням таблиць, а не відкатом.

## Структура проєкту

```
CriticalCrust/
├── docker-compose.yml      # PostgreSQL, pgAdmin, контейнер додатка
├── Dockerfile              # збірка додатка (multi-stage)
├── .env.example            # приклад змінних середовища
├── Program.cs              # точка входу: застосування міграцій
├── Models/                 # сутності та enum OrderStatus
├── Requests/               # вхідні типи запитів (CreateOrderRequest тощо)
├── Results/                # типи результатів аналітичних запитів
├── Data/                   # CrustContext і налаштування моделі
├── Services/               # бізнес-логіка (OrderService, OrderStatusRules)
├── Sql/                    # SQL аналітичних запитів
├── Migrations/             # міграції EF Core
├── docs/                   # schema.md, queries.md
└── test/                   # інтеграційні та модульні тести
```

## Приклади використання

Сервіс отримує контекст бази через конструктор. Оформлення замовлення, зміна статусу та аналітика за клієнтами:

```csharp
using var db = new CrustContext();
var service = new OrderService(db);

// Створення замовлення: клієнт 1, інгредієнт 1, 3 пачки
var order = service.CreateOrder(new CreateOrderRequest
{
    CustomerID = 1,
    Items = new List<OrderLineRequest>
    {
        new OrderLineRequest { IngredientID = 1, Quantity = 3 }
    }
});

// Зміна статусу з перевіркою дозволених переходів і версії запису
order = service.ChangeStatus(order.ID, OrderStatus.Processing, order.Version);
order = service.ChangeStatus(order.ID, OrderStatus.Paid, order.Version);

// Аналітика: цінність клієнтів
foreach (var row in service.GetCustomerValue())
{
    Console.WriteLine($"{row.Name}: {row.TotalSpent}");
}
```

Життєвий цикл замовлення: `Created` → `Processing` → `Paid` → `Shipped` → `Delivered`. З `Created` та `Processing` замовлення можна відхилити (`Rejected`). Після оплати ціни позицій фіксуються.

Докладніше про схему див. [docs/schema.md](docs/schema.md), про аналітичні запити — [docs/queries.md](docs/queries.md).