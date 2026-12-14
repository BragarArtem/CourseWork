public static class TestData
{
    public static void SeedCustomerAndIngredient(CrustContext db)
    {
        db.Ingredients.Add(new Ingredient
        {
            Name = "Борошно",
            Price = 200,
            PackSize = 800,
            Category = new Category { Name = "Борошно" },
            Unit = new Unit { Name = "Грам" }
        });
        db.Customers.Add(new Customer { Name = "Mattew" });
        db.SaveChanges();
    }

    public static Order CreateOrder(CrustContext db, int quantity = 1)
    {
        var service = new OrderService(db);
        return service.CreateOrder(new CreateOrderRequest
        {
            CustomerID = 1,
            Items = new List<OrderLineRequest>
            {
                new OrderLineRequest { IngredientID = 1, Quantity = quantity }
            }
        });
    }
}