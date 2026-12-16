# Схема бази даних

База даних: PostgreSQL 17. Схема описана класами-сутностями EF Core (code-first) і створюється міграціями з папки `Migrations/`. Назви таблиць збігаються з назвами `DbSet` у `CrustContext`, назви стовпців зі стилем C#; PostgreSQL зберігає регістр, тому в сирому SQL імена беруться в подвійні лапки (`"Orders"`, `"ID"`).

## Діаграма сутність-зв'язок (ERD)

![ERD](erd.png)

```mermaid
erDiagram
    Customers ||--o{ Orders : places
    Orders ||--|{ ItemQuantities : contains
    Ingredients ||--o{ ItemQuantities : "ordered in"
    Categories ||--o{ Ingredients : groups
    Units ||--o{ Ingredients : measures
    Recipes ||--|{ RecipeItemQuantities : needs
    Ingredients ||--o{ RecipeItemQuantities : "used in"
    Recipes ||--o{ RecipeTastes : has
    Tastes ||--o{ RecipeTastes : describes

    Customers {
        int ID PK
        text Name
        text Phone
        text Email UK
        text City
        text Street
        text Building
    }
    Orders {
        int ID PK
        int CustomerID FK
        timestamptz CreatedAt
        text Status
        xid xmin "токен конкурентності"
    }
    ItemQuantities {
        int ID PK
        int OrderID FK
        int IngredientID FK
        int Quantity
        numeric UnitPrice "ціна на момент оплати"
    }
    Ingredients {
        int ID PK
        text Name
        numeric Price
        numeric PackSize
        int CategoryID FK
        int UnitID FK
        timestamptz DeletedAt "soft delete"
    }
    Categories {
        int ID PK
        text Name UK
    }
    Units {
        int ID PK
        text Name UK
    }
    Recipes {
        int ID PK
        text Name
        text Description
        int Version "лічильник версії"
    }
    RecipeItemQuantities {
        int ID PK
        int RecipeID FK
        int IngredientID FK
        numeric Quantity
    }
    Tastes {
        int ID PK
        text Name UK
    }
    RecipeTastes {
        int ID PK
        int RecipeID FK
        int TasteID FK
    }
```

Дві зв'язки багато-до-багатьох розв'язані проміжними таблицями: `Orders` ↔ `Ingredients` через `ItemQuantities`, `Recipes` ↔ `Ingredients` через `RecipeItemQuantities`, `Recipes` ↔ `Tastes` через `RecipeTastes`.

Правило «у замовленні є хоча б одна позиція» база не може виразити звичайними обмеженнями, тому воно перевіряється в сервісі перед записом.

## Опис таблиць

Первинні ключі всіх таблиць: `ID`, `integer`, автоінкремент (identity). Усі рядки зберігаються як `text`.

### Таблиця: `Customers`

Призначення: клієнти, які оформлюють замовлення.

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор клієнта |
| Name | text | NOT NULL | Ім'я клієнта |
| Phone | text | NULL | Телефон |
| Email | text | UNIQUE, NULL | Електронна пошта |
| City | text | NULL | Місто |
| Street | text | NULL | Вулиця |
| Building | text | NULL | Будинок |

Індекси: унікальний індекс на `Email`.

Зв'язки: один-до-багатьох з `Orders`.

### Таблиця: `Orders`

Призначення: замовлення інгредієнтів. Загальна сума в таблиці не зберігається, а рахується із позицій.

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор замовлення |
| CustomerID | integer | NOT NULL, FOREIGN KEY → Customers | Клієнт |
| CreatedAt | timestamptz | NOT NULL | Час створення (UTC) |
| Status | text | NOT NULL | Статус: `Created`, `Processing`, `Paid`, `Shipped`, `Delivered`, `Rejected` |
| xmin | xid | системний стовпець | Версія рядка для оптимістичного блокування (у C# властивість `Version`) |

Індекси: складений індекс `IX_Orders_CustomerID_CreatedAt` на (`CustomerID`, `CreatedAt`). Він обслуговує вибірку замовлень клієнта з сортуванням за датою і пагінацією, а за лівим префіксом заміняє окремий індекс на зовнішній ключ `CustomerID`.

Обмеження CHECK: `CK_Order_Status`: `Status` має бути одним зі значень `Created`, `Processing`, `Paid`, `Shipped`, `Delivered`, `Rejected`.

Зв'язки: багато-до-одного з `Customers`; один-до-багатьох з `ItemQuantities` (каскадне видалення).

### Таблиця: `ItemQuantities`

Призначення: позиції замовлення, тобто скільки цілих пачок інгредієнта замовлено.

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор позиції |
| OrderID | integer | NOT NULL, FOREIGN KEY → Orders, ON DELETE CASCADE | Замовлення |
| IngredientID | integer | NOT NULL, FOREIGN KEY → Ingredients, ON DELETE RESTRICT | Інгредієнт |
| Quantity | integer | NOT NULL | Кількість пачок |
| UnitPrice | numeric(10,2) | NULL | Ціна пачки, зафіксована в момент оплати |

Індекси: унікальний індекс на (`OrderID`, `IngredientID`), тобто той самий інгредієнт у замовленні лише один раз; індекс на `IngredientID`.
Обмеження CHECK: `CK_ItemQuantity_Positive`: `Quantity` > 0.
Зв'язки: багато-до-одного з `Orders` та `Ingredients`.

### Таблиця: `Ingredients`

Призначення: каталог інгредієнтів.

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор інгредієнта |
| Name | text | NOT NULL | Назва |
| Price | numeric(10,2) | NOT NULL | Ціна пачки |
| PackSize | numeric(8,3) | NOT NULL | Розмір пачки в одиницях `Unit` |
| CategoryID | integer | NOT NULL, FOREIGN KEY → Categories | Категорія |
| UnitID | integer | NOT NULL, FOREIGN KEY → Units | Одиниця виміру |
| DeletedAt | timestamptz | NULL | Мітка soft delete; `NULL` означає, що інгредієнт активний |

Індекси: частковий унікальний `IX_Ingredients_Name` на `Name` (WHERE "DeletedAt" IS NULL); частковий `IX_Ingredients_CategoryID` на `CategoryID` (WHERE "DeletedAt" IS NULL); індекс на `UnitID` (зовнішній ключ).
Обмеження CHECK: `CK_Ingredient_Price_NonNegative`: `Price` >= 0; `CK_Ingredient_PackSize_Positive`: `PackSize` > 0.


Зв'язки: багато-до-одного з `Categories` і `Units`; один-до-багатьох з `ItemQuantities` та `RecipeItemQuantities`.

### Таблиця: `Categories`

Призначення: довідник категорій інгредієнтів (борошно, цукор тощо).

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор категорії |
| Name | text | NOT NULL, UNIQUE | Назва |

Індекси: унікальний індекс на `Name`.

Зв'язки: один-до-багатьох з `Ingredients`.

### Таблиця: `Units`

Призначення: довідник одиниць виміру (грам, мілілітр, штука тощо).

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор одиниці |
| Name | text | NOT NULL, UNIQUE | Назва |

Індекси: унікальний індекс на `Name`.

Зв'язки: один-до-багатьох з `Ingredients`.

### Таблиця: `Recipes`

Призначення: рецепти.

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор рецепта |
| Name | text | NOT NULL | Назва |
| Description | text | NOT NULL | Опис |

Зв'язки: один-до-багатьох з `RecipeItemQuantities` та `RecipeTastes`.

### Таблиця: `RecipeItemQuantities`

Призначення: склад рецепта, тобто скільки інгредієнта потрібно в одиницях його виміру (наприклад, 200 грам).

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор рядка складу |
| RecipeID | integer | NOT NULL, FOREIGN KEY → Recipes | Рецепт |
| IngredientID | integer | NOT NULL, FOREIGN KEY → Ingredients | Інгредієнт |
| Quantity | numeric(6,3) | NOT NULL | Кількість в одиницях виміру інгредієнта |

Індекси: унікальний індекс на (`RecipeID`, `IngredientID`); індекс на `IngredientID`.

### Таблиця: `Tastes`

Призначення: довідник смаків.

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор смаку |
| Name | text | NOT NULL, UNIQUE | Назва |

Індекси: унікальний індекс на `Name`.

### Таблиця: `RecipeTastes`

Призначення: смаки рецепта (зв'язок багато-до-багатьох).

| Стовпець | Тип | Обмеження | Опис |
| --- | --- | --- | --- |
| ID | integer | PRIMARY KEY | Ідентифікатор |
| RecipeID | integer | NOT NULL, FOREIGN KEY → Recipes | Рецепт |
| TasteID | integer | NOT NULL, FOREIGN KEY → Tastes | Смак |

Індекси: унікальний індекс на (`RecipeID`, `TasteID`); індекс на `TasteID`.

## Рішення щодо дизайну

### Нормалізація

Схема приведена до третьої нормальної форми:

- Усі стовпці атомарні: адреса клієнта розбита на `City`, `Street`, `Building`.
- Одиниці виміру й категорії винесені в довідники `Units` та `Categories`, тож назва одиниці записана в одному місці і не може мати кількох написань (`кг`, `Кг`, `kg`).
- Сума замовлення не зберігається: вона виводиться з `Quantity × ціна` по позиціях, тому її неможливо розсинхронізувати з позиціями.
- Атрибути зв'язків (кількість у замовленні, кількість у рецепті) лежать у проміжних таблицях, бо залежать від пари сутностей, а не від однієї з них.
- Під час створення інгредієнта в одній транзакції шукаються або створюються довідники `Categories` та `Units` за нормалізованою назвою (`Trim`).
- Якщо два паралельні запити одночасно намагаються створити нову категорію з однаковою назвою і другий отримує порушення унікальності (`23505` / `unique_violation`): Обираємо повторне читання існуючої категорії в межах транзакції (або повторну спробу отримання вже створеного запису) замість падіння всього сценарію через гонку за довідник. Якщо ж конфлікт виникає не через паралельне створення довідника (або повторне читання не знаходить запис), транзакція відкочується й помилка передається через `DbExceptionMapper`.

### Свідомі компроміси

- **`ItemQuantities.UnitPrice` дублює ціну інгредієнта.** Це не порушення нормалізації, а окремий факт: ціна, за якою оплачено замовлення. До оплати поле порожнє й сума рахується за поточною ціною `Ingredients.Price`. При переході в `Paid` ціна фіксується, тож зміна прайсу не переписує історію.
- **Проміжні таблиці мають власний `ID`**, а не складений первинний ключ. Унікальність пари забезпечує унікальний індекс. Це спрощує зв'язки в EF Core за рахунок одного зайвого стовпця.
- **Soft delete лише для `Ingredients`.** Інгредієнт, що трапляється в старих замовленнях і рецептах, фізично видаляти не можна. Замість цього ставиться `DeletedAt`, а зв'язок `ItemQuantities` → `Ingredients` має `ON DELETE RESTRICT`, тому база відмовить у фізичному видаленні використаного інгредієнта.
- **Одиниця виміру зберігається в `Ingredients`, а не в `Categories`.** Різні інгредієнти однієї категорії можуть мірятися по-різному. Зміна одиниці існуючого інгредієнта не виконується на місці: старий запис архівується, створюється новий. Інакше «2 кг» у старих замовленнях мовчки стали б «2 г».
- **Кількість у замовленні це ціле число пачок (`integer`)**, у рецепті десяткове (`numeric`) в одиницях виміру інгредієнта.
- **Статус замовлення зберігається текстом**, а не числом. Це читабельніше в SQL-запитах і не залежить від порядку значень у `enum` у коді. Допустимий набір значень додатково захищає CHECK `CK_Order_Status`, а дозволені переходи між статусами описані в коді (`OrderStatusRules`).
- **Оптимістичне блокування замовлень через `xmin`.** Це системний стовпець PostgreSQL, який база оновлює сама при кожній зміні рядка. Окремого поля версії в схемі нема: EF Core додає перевірку `xmin` до `UPDATE`.
- **Глобальний фільтр запитів для `Ingredients`.** Звичайні запити бачать лише рядки з `DeletedAt IS NULL`. Історія замовлень і склад рецептів посилаються на архівні інгредієнти, тому ці читання використовують `IgnoreQueryFilters()`. Сирий SQL фільтр не застосовує.
- **Повторне видалення інгредієнта.** Видалення вже видаленого інгредієнта дає `ConflictException`, а не тиху відсутність дій: так клієнт бачить, що стан не відповідає очікуваному.
- **Рецепти після заміни одиниці.** Рецепти лишаються посилатися на старий (архівний) інгредієнт і не переносяться на новий: кількість у складі рецепта задана в старій одиниці, тому перенесення мовчки змінило б склад.

### Поведінка при видаленні

| Зв'язок | Поведінка | Причина |
| --- | --- | --- |
| `Orders` → `ItemQuantities` | CASCADE | Позиції не існують без замовлення |
| `Ingredients` ← `ItemQuantities` | RESTRICT | Збереження історії замовлень |
| `Customers` ← `Orders` | RESTRICT | Клієнта з замовленнями видаляти не можна |

### Стратегія індексування

- Унікальні індекси на назвах довідників (`Units`, `Categories`, `Tastes`) і на `Customers.Email` захищають від дублікатів і пришвидшують пошук за ними.
- Складені унікальні індекси на парах у проміжних таблицях забезпечують відсутність дублікатів у замовленні, рецепті й смаках рецепта. Оскільки перший стовпець пари збігається з одним із зовнішніх ключів, він же прискорює вибірку позицій за замовленням чи рецептом.
- Для другого зовнішнього ключа кожної проміжної таблиці (`IngredientID`, `TasteID`) EF Core створює окремий індекс.
- Аналітичні запити (див. `docs/queries.md`) групують за клієнтом і з'єднують `Customers`, `Orders` та `ItemQuantities`: ці з'єднання використовують складений індекс IX_Orders_CustomerID_CreatedAt та складений індекс позицій.
- Явний індекс `IX_Orders_CustomerID_CreatedAt` та CHECK-обмеження `CK_Order_Status` і `CK_ItemQuantity_Positive` додані з обґрунтуваннями вище.
- Частковий індекс `IX_Ingredients_CategoryID` (WHERE "DeletedAt" IS NULL) обслуговує вибірку активних інгредієнтів категорії з сортуванням за ціною та пагінацією. Архівні рядки читаються рідко, тому в індекс не потрапляють, і він менший.
- CHECK-обмеження `CK_Ingredient_Price_NonNegative` і `CK_Ingredient_PackSize_Positive` не дозволяють від'ємну ціну та нульовий розмір пачки, навіть якщо валідацію в сервісі обійдуть. Нульова пачка зламала б розрахунок собівартості (ділення на розмір пачки).
