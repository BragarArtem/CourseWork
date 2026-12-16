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