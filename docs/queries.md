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
- Результат відсортований за сумою витрат за спаданням.

### Приклад виводу

Результат запиту на даних інтеграційного тесту `CustomerValueTests`: один клієнт, два оплачені замовлення (3 пачки і 1 пачка інгредієнта з ціною пачки 200) і одне неоплачене замовлення на 5 пачок, яке до розрахунку не входить. Стовпці `FirstOrder` і `LastOrder` у прикладі пропущено, бо це час створення замовлень.

| ID | Name | OrdersCount | TotalSpent | AverageOrderValue | CustomerTier |
| --- | --- | --- | --- | --- | --- |
| 1 | Mattew | 2 | 800.00 | 400.00 | Intermediate |

Перевірка вручну: (3 × 200) + (1 × 200) = 800; 800 / 2 = 400; два замовлення потрапляють у рівень `Intermediate` (поріг 2).

### Обмеження

- Клієнти без жодного замовлення в оплачених статусах у результат не потрапляють.
- Для замовлень до оплати `UnitPrice` порожній, тому вони навмисно виключені з розрахунку.