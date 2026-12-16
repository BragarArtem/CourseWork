-- Аналітичний запит C5: собівартість рецептів і рейтинг у межах кожного смаку.
-- Примітка: сирий SQL не застосовує глобальний фільтр EF Core, тому архівовані
-- інгредієнти враховуються (коректно для історичної собівартості рецепта).
-- Обмеження: розрахунок виконується за поточною ціною інгредієнта, а не історичною.
WITH recipe_costs AS (
    SELECT
        r."ID" AS "RecipeID",
        r."Name" AS "RecipeName",
        ROUND(SUM((riq."Quantity" / i."PackSize") * i."Price"), 2) AS "TotalCost"
    FROM "Recipes" r
    JOIN "RecipeItemQuantities" riq ON riq."RecipeID" = r."ID"
    JOIN "Ingredients" i ON i."ID" = riq."IngredientID"
    GROUP BY r."ID", r."Name"
    HAVING SUM((riq."Quantity" / i."PackSize") * i."Price") > 0
)
SELECT
    rc."RecipeID",
    rc."RecipeName",
    t."Name" AS "TasteName",
    rc."TotalCost",
    RANK() OVER (
        PARTITION BY t."ID"
        ORDER BY rc."TotalCost" ASC
    ) AS "RankInTaste",
    ROUND(
        rc."TotalCost" - AVG(rc."TotalCost") OVER (PARTITION BY t."ID"),
        2
    ) AS "DiffFromTasteAvg"
FROM recipe_costs rc
JOIN "RecipeTastes" rt ON rt."RecipeID" = rc."RecipeID"
JOIN "Tastes" t ON t."ID" = rt."TasteID"
ORDER BY t."Name" ASC, "RankInTaste" ASC, rc."RecipeName" ASC;
