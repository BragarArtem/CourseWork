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