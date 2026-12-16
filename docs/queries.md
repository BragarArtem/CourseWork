# Аналітичні запити проєкту Critical Crust

Усі приклади виводу нижче відповідають детермінованому набору демо-даних із файлу `demo/seed.sql`.

---

## 1. Цінність клієнтів (Роль A — A5)

**Бізнес-питання:** Хто наші найцінніші клієнти, який у них середній чек і до якого рівня лояльності вони належать?

### SQL (`Sql/CustomerValue.sql`)
```sql
WITH customer_stats AS(
	SELECT c."ID", c."Name", 
		COUNT(DISTINCT o."ID") AS "OrderCount",
		SUM(iq."Quantity" * iq."UnitPrice") AS "TotalSpent",
		MIN(o."CreatedAt") AS "FirstOrder",
		MAX(o."CreatedAt") AS "LastOrder"
	FROM "Customers" c
	JOIN "Orders" o ON o."CustomerID" = c."ID"
	JOIN "ItemQuantities" iq ON iq."OrderID" = o."ID"
	WHERE o."Status" IN ('Paid', 'Shipped', 'Delivered')
	GROUP BY c."ID", c."Name"
)
SELECT 
	customer_stats."ID", 
	customer_stats."Name", 
	"OrderCount", 
	"TotalSpent", 
	"FirstOrder", 
	"LastOrder",
	ROUND("TotalSpent" / "OrderCount", 2) AS "AverageOrderValue",
	Case
		WHEN "OrderCount" >= 10 THEN 'V.I.P.'
		WHEN "OrderCount" >= 5 THEN 'Special'
		WHEN "OrderCount" >= 2 THEN 'Intermediate'
		ELSE 'Newbie'
	END AS "CustomerTier"
FROM customer_stats
ORDER BY "TotalSpent" DESC
```

### Пояснення
- CTE `customer_stats` агрегує лише оплачені/відправлені/доставлені замовлення (`Paid`, `Shipped`, `Delivered`), рахуючи кількість замовлень, загальну суму за зафіксованою `UnitPrice`, першу та останню дату замовлення.
- У фінальному `SELECT` обчислюється середній чек (`AverageOrderValue`) та присвоюється рівень лояльності через `CASE` (`V.I.P.`, `Special`, `Intermediate`, `Newbie`).
- У коді запит виконується через `Database.SqlQueryRaw<CustomerValueRow>(sql)` без динамічної конкатенації.

### Приклад виводу на демо-даних (`demo/seed.sql`)
| ID | Name | OrderCount | TotalSpent | FirstOrder | LastOrder | AverageOrderValue | CustomerTier |
|---:|---|---:|---:|---|---|---:|---|
| 1 | Олександр Коваленко | 11 | 24650.00 | 2026-09-03 | 2026-12-12 | 2240.91 | V.I.P. |
| 2 | Ірина Мельник | 6 | 12200.00 | 2026-09-18 | 2026-12-03 | 2033.33 | Special |
| 3 | Дмитро Шевченко | 4 | 7665.00 | 2026-09-24 | 2026-12-04 | 1916.25 | Intermediate |
| 5 | Максим Ткаченко | 3 | 4705.00 | 2026-10-08 | 2026-12-05 | 1568.33 | Intermediate |
| 6 | Анна Кравченко | 2 | 4080.00 | 2026-10-11 | 2026-11-18 | 2040.00 | Intermediate |
| 4 | Олена Бондаренко | 2 | 3130.00 | 2026-11-01 | 2026-11-29 | 1565.00 | Intermediate |
| 7 | Сергій Олійник | 2 | 2810.00 | 2026-10-20 | 2026-11-25 | 1405.00 | Intermediate |
| 8 | Наталія Поліщук | 1 | 1320.00 | 2026-12-07 | 2026-12-07 | 1320.00 | Newbie |
| 10 | Марія Лисенко | 1 | 1010.00 | 2026-12-01 | 2026-12-01 | 1010.00 | Newbie |
| 9 | Артем Савченко | 1 | 675.00 | 2026-11-12 | 2026-11-12 | 675.00 | Newbie |


---

## 2. Топ інгредієнтів у категорії за місяцями (Роль B — B5)

**Бізнес-питання:** Які інгредієнти найбільше замовляють у кожній категорії по місяцях?

### SQL
> **Примітка для Ролі B:** вставте фінальний SQL-запит із вашого коду (використовує `DATE_TRUNC('month', "CreatedAt")`, `HAVING`, `ROW_NUMBER() OVER (PARTITION BY ...)`), опис обмеження щодо поточної ціни інгредієнта та таблицю реального виводу після запуску на `demo/seed.sql`.
```sql
WITH monthly AS (
    SELECT
        c."ID" AS "CategoryID",
        c."Name" AS "CategoryName",
        i."ID" AS "IngredientID",
        i."Name" AS "IngredientName",
        DATE_TRUNC('month', o."CreatedAt") AS "Month",
        SUM(iq."Quantity") AS "PacksOrdered",
        SUM(iq."Quantity" * i."Price") AS "Revenue"
    FROM "ItemQuantities" iq
    JOIN "Orders" o ON o."ID" = iq."OrderID"
    JOIN "Ingredients" i ON i."ID" = iq."IngredientID"
    JOIN "Categories" c ON c."ID" = i."CategoryID"
    GROUP BY c."ID", c."Name", i."ID", i."Name", DATE_TRUNC('month', o."CreatedAt")
    HAVING SUM(iq."Quantity") >= 2
),
ranked AS (
    SELECT *,
        ROW_NUMBER() OVER (
            PARTITION BY "CategoryID", "Month"
            ORDER BY "PacksOrdered" DESC, "IngredientID"
        ) AS "Rank"
    FROM monthly
)
SELECT * FROM ranked WHERE "Rank" <= 3
ORDER BY "CategoryName", "Month", "Rank";
```
### Пояснення
- CTE `monthly` об'єднує `ItemQuantities`, `Orders`, `Ingredients` та `Categories` і групує за категорією, інгредієнтом і місяцем (`DATE_TRUNC('month', "CreatedAt")`), рахуючи `SUM` пачок і виручки.
- `HAVING` відсікає випадкові малі значення: у результат потрапляють лише інгредієнти, яких замовлено не менше двох пачок за місяць.
- CTE `ranked` додає `ROW_NUMBER() OVER (PARTITION BY "CategoryID", "Month" ORDER BY "PacksOrdered" DESC, "IngredientID")`, тож нумерація починається заново для кожної пари «категорія, місяць». Другий ключ сортування робить порядок стабільним при однакових кількостях.
- Фінальний `SELECT` залишає перші три позиції (`"Rank" <= 3`).
- У коді запит виконується через `Database.SqlQueryRaw<TopIngredientRow>(sql)`, без конкатенації рядків.

### Обмеження
Виручка рахується за **поточною ціною** інгредієнта (`Ingredients.Price`), а не за ціною на момент замовлення. Якщо ціна змінювалась, виручка за минулі місяці відрізнятиметься від фактичної. Також запит не відрізняє статуси замовлень: враховуються всі.

### Приклад виводу на демо-даних (`demo/seed.sql`)
Категорія «Сири», усі місяці (повний результат містить усі п'ять категорій).

| CategoryName | Month | IngredientName | PacksOrdered | Revenue | Rank |
|---|---|---|---:|---:|---:|
| Сири | 2026-09 | Моцарела для піци | 7 | 2030.00 | 1 |
| Сири | 2026-09 | Пармезан витриманий | 2 | 960.00 | 2 |
| Сири | 2026-09 | Горгонзола | 2 | 720.00 | 3 |
| Сири | 2026-10 | Моцарела для піци | 10 | 2900.00 | 1 |
| Сири | 2026-10 | Пармезан витриманий | 3 | 1440.00 | 2 |
| Сири | 2026-10 | Горгонзола | 2 | 720.00 | 3 |
| Сири | 2026-11 | Моцарела для піци | 19 | 5510.00 | 1 |
| Сири | 2026-11 | Горгонзола | 3 | 1080.00 | 2 |
| Сири | 2026-11 | Чедер червоний | 3 | 780.00 | 3 |
| Сири | 2026-12 | Моцарела для піци | 17 | 4930.00 | 1 |
| Сири | 2026-12 | Пармезан витриманий | 6 | 2880.00 | 2 |
| Сири | 2026-12 | Чедер червоний | 2 | 520.00 | 3 |

## 3. Собівартість рецептів та рейтинг у межах смаку (Роль C — C5)

**Бізнес-питання:** Які рецепти найдешевші й найдорожчі в межах кожного смаку та наскільки вони відхиляються від середньої собівартості свого смаку?

### SQL (`Sql/RecipeCostAnalytics.sql`)
```sql
WITH customer_stats AS(
	SELECT c."ID", c."Name", 
		COUNT(DISTINCT o."ID") AS "OrderCount",
		SUM(iq."Quantity" * iq."UnitPrice") AS "TotalSpent",
		MIN(o."CreatedAt") AS "FirstOrder",
		MAX(o."CreatedAt") AS "LastOrder"
	FROM "Customers" c
	JOIN "Orders" o ON o."CustomerID" = c."ID"
	JOIN "ItemQuantities" iq ON iq."OrderID" = o."ID"
	WHERE o."Status" IN ('Paid', 'Shipped', 'Delivered')
	GROUP BY c."ID", c."Name"
)
SELECT 
	customer_stats."ID", 
	customer_stats."Name", 
	"OrderCount", 
	"TotalSpent", 
	"FirstOrder", 
	"LastOrder",
	ROUND("TotalSpent" / "OrderCount", 2) AS "AverageOrderValue",
	RANK() OVER (ORDER BY "TotalSpent" DESC) AS "Rank",
	Case
		WHEN "OrderCount" >= 10 THEN 'V.I.P.'
		WHEN "OrderCount" >= 5 THEN 'Special'
		WHEN "OrderCount" >= 2 THEN 'Intermediate'
		ELSE 'Newbie'
	END AS "CustomerTier"
FROM customer_stats
ORDER BY "Rank", customer_stats."ID"
```

### Пояснення та обмеження
- CTE `recipe_costs` рахує собівартість кожного рецепта за формулою `SUM((Quantity / PackSize) * Price)`. Оскільки `Quantity` і `PackSize` зберігаються в одній одиниці виміру (прив'язаній до інгредієнта), ділення виконується напряму.
- `HAVING SUM(...) > 0` відсікає рецепти з нульовою собівартістю (захист від дір у даних).
- Приєднання `RecipeTastes` та `Tastes` дозволяє рецепту з кількома смаками потрапити у відповідні рейтинги.
- Віконна функція `RANK() OVER (PARTITION BY t."ID" ORDER BY rc."TotalCost" ASC)` формує рейтинг від найдешевшого до найдорожчого в межах смаку, а `AVG() OVER (PARTITION BY t."ID")` обчислює відхилення від середньої собівартості смаку.
- **Архівні інгредієнти:** сирий SQL ігнорує глобальний фільтр EF Core, тому архівовані інгредієнти (`DeletedAt IS NOT NULL`) враховуються у собівартості рецептів, що коректно для історичного складу.
- **Обмеження:** собівартість розраховується за **поточною** ціною інгредієнта в таблиці `Ingredients`, а не за історичною ціною на момент створення рецепта.

### Приклад виводу на демо-даних (`demo/seed.sql`, перші 12 рядків)
| RecipeID | RecipeName | TasteName | TotalCost | RankInTaste | DiffFromTasteAvg |
|---:|---|---|---:|---:|---:|
| 1 | Маргарита Класична | Вегетаріанський | 104.85 | 1 | -41.19 |
| 9 | Грибна Класика | Вегетаріанський | 107.45 | 2 | -38.59 |
| 10 | Середземноморська | Вегетаріанський | 125.75 | 3 | -20.29 |
| 8 | Песто та Чері | Вегетаріанський | 148.10 | 4 | +2.06 |
| 13 | Трюфельна Спешл | Вегетаріанський | 190.25 | 5 | +44.21 |
| 3 | Чотири Сири | Вегетаріанський | 199.85 | 6 | +53.81 |
| 11 | Гостра Яловичина | Гострий | 144.05 | 1 | -3.40 |
| 15 | Салямі Пікантна | Гострий | 148.00 | 2 | +0.55 |
| 2 | Пепероні Діабло | Гострий | 150.30 | 3 | +2.85 |
| 1 | Маргарита Класична | Класичний | 104.85 | 1 | -32.99 |
| 9 | Грибна Класика | Класичний | 107.45 | 2 | -30.39 |
| 12 | Прошуто та Рукола | Класичний | 169.30 | 3 | +31.46 |


# Складні запити

Кожен запис містить бізнес-питання, SQL із коду, пояснення та приклад виводу. Імена таблиць і стовпців беруться в лапки, бо PostgreSQL зберігає регістр.

## Запит A5: цінність клієнтів

Розташування в коді: `Sql/CustomerValue.sql`, метод `OrderService.GetCustomerValue`.

### Бізнес-питання

Які клієнти найцінніші: скільки замовлень вони зробили, на яку суму, який у них середній чек і до якого рівня лояльності вони належать?

### SQL-запит

```sql
WITH customer_stats AS (
    SELECT c."ID", c."Name",
        COUNT(DISTINCT o."ID") AS "OrdersCount",
        SUM(iq."Quantity" * iq."UnitPrice") AS "TotalSpent",
        MIN(o."CreatedAt") AS "FirstOrder",
        MAX(o."CreatedAt") AS "LastOrder"
    FROM "Customers" c
    JOIN "Orders" o ON o."CustomerID" = c."ID"
    JOIN "ItemQuantities" iq ON iq."OrderID" = o."ID"
    WHERE o."Status" IN ('Paid', 'Shipped', 'Delivered')
    GROUP BY c."ID", c."Name"
)
SELECT
    customer_stats."ID",
    customer_stats."Name",
    "OrdersCount",
    "TotalSpent",
    "FirstOrder",
    "LastOrder",
    ROUND("TotalSpent" / "OrdersCount", 2) AS "AverageOrderValue",
    CASE
        WHEN "OrdersCount" >= 10 THEN 'V.I.P.'
        WHEN "OrdersCount" >= 5 THEN 'Special'
        WHEN "OrdersCount" >= 2 THEN 'Intermediate'
        ELSE 'Newbie'
    END AS "CustomerTier"
FROM customer_stats
ORDER BY "TotalSpent" DESC
```

### Пояснення

- CTE `customer_stats` рахує підсумки по кожному клієнтові, а зовнішній запит додає похідні значення й рівень.
- JOIN трьох таблиць: `Customers` → `Orders` → `ItemQuantities`.
- Враховуються лише замовлення в статусах `Paid`, `Shipped`, `Delivered`, тобто ті, що принесли гроші. Для них ціна позицій уже зафіксована в `UnitPrice`, тому сума не залежить від поточного прайсу.
- Після з'єднання з позиціями кожне замовлення розмножується на кількість своїх позицій, тому кількість замовлень рахується як `COUNT(DISTINCT o."ID")`, а не `COUNT(*)`.
- Сума за клієнтом це `SUM(Quantity × UnitPrice)` по всіх його позиціях.
- Середній чек це сума, поділена на кількість замовлень. Ділення на нуль неможливе, бо клієнт потрапляє в CTE лише через замовлення.
- Рівень клієнта визначає `CASE` за кількістю замовлень (пороги записані від найвищого до найнижчого). Пороги підібрані під обсяг демо-даних.
- `RANK() OVER (ORDER BY "TotalSpent" DESC)` дає клієнтам місце за сумою витрат. Клієнти з однаковою сумою мають однаковий ранг, а наступний номер пропускається (1, 2, 2, 4). Результат відсортований за рангом, а за рівності за `ID`.

### Приклад виводу

### Приклад виводу

Результат запиту на даних тесту `GetCustomerValue_RanksCustomersBySpent_TiesShareRank`: три клієнти, у кожного по одному оплаченому замовленню з інгредієнта з ціною пачки 200. Anna купила 5 пачок, Mattew і Oleh по 3. Стовпці `FirstOrder` і `LastOrder` пропущено, бо це час створення замовлень.

| ID | Name | OrderCount | TotalSpent | AverageOrderValue | Rank | CustomerTier |
| --- | --- | --- | --- | --- | --- | --- |
| 2 | Anna | 1 | 1000.00 | 1000.00 | 1 | Newbie |
| 1 | Mattew | 1 | 600.00 | 600.00 | 2 | Newbie |
| 3 | Oleh | 1 | 600.00 | 600.00 | 2 | Newbie |

Перевірка вручну: 5 × 200 = 1000, 3 × 200 = 600. Mattew і Oleh витратили порівну, тому обидва мають ранг 2.

### Обмеження

- Клієнти без жодного замовлення в оплачених статусах у результат не потрапляють.
- Для замовлень до оплати `UnitPrice` порожній, тому вони навмисно виключені з розрахунку.