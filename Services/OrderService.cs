using Microsoft.EntityFrameworkCore;

public class OrderService
{
    private readonly CrustContext _db;
    public OrderService(CrustContext db)
    {
        _db = db;
    }
    public Order CreateOrder(CreateOrderRequest request)
    {
        if(request.Items.Count == 0)
        {
            throw new ArgumentException("Items must not be empty");
        }
        var seen = new HashSet<int>();
        foreach(var line in request.Items)
        {
            if(line.Quantity <= 0)
            {
                throw new ArgumentException("Quantity must be greater than 0");
            }
            if (!seen.Add(line.IngredientID)) 
            {
                throw new ArgumentException("Ingredient is listed twice");
            }
        }
        bool exists = _db.Customers.Any(c => c.ID == request.CustomerID);
        if (!exists)
        {
            throw new ArgumentException("Customer does not exist");
        }
        List<int> ids = request.Items.Select(line => line.IngredientID).ToList();
        var found = _db.Ingredients
            .Where(i => ids.Contains(i.ID) && i.DeletedAt == null)
            .ToList();
        if(ids.Count != found.Count)
        {
            throw new ArgumentException($"{ids.Count - found.Count} Ingredients do not exist or are archived");
        }
        var order = new Order
        {
            CustomerID = request.CustomerID,
            CreatedAt = DateTimeOffset.UtcNow,
            Status = OrderStatus.Created
        };
        foreach(var line in request.Items)
        {
            var itemQuantity = new ItemQuantity
            {
                IngredientID = line.IngredientID,
                Quantity = line.Quantity
            };
            order.Items.Add(itemQuantity);
        }
        using var tx = _db.Database.BeginTransaction();
        _db.Orders.Add(order);
        _db.SaveChanges();
        tx.Commit();
        var created = _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Ingredient)
            .Single(o => o.ID == order.ID);
        return created;
    }
    public Order ChangeStatus(int orderID, OrderStatus newStatus, uint expectedVersion)
    {
        var loadedOrder = _db.Orders
        .Include(o => o.Items)
            .ThenInclude(items => items.Ingredient)
        .SingleOrDefault(o => o.ID == orderID);

        if(loadedOrder == null)
        {
            throw new ArgumentException("Order does not exist");
        }
        if(!OrderStatusRules.CanMove(loadedOrder.Status, newStatus))
        {
            throw new InvalidOperationException($"can not move order from {loadedOrder.Status} to {newStatus}");
        }
        loadedOrder.Status = newStatus;
        _db.Entry(loadedOrder).Property(o => o.Version).OriginalValue = expectedVersion;
        if(newStatus == OrderStatus.Paid)
        {
            foreach(var item in loadedOrder.Items)
            {
                item.UnitPrice = item.Ingredient.Price;
            }
        }
        try
        {
            _db.SaveChanges();
        }
        catch(DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Order status has been changed after it was read for the last time");
        }
        return loadedOrder;
    }
    public void DeleteOrder(int orderID)
    {
        var selectedOrder = _db.Orders.SingleOrDefault(o => o.ID == orderID);
        if(selectedOrder == null)
        {
            throw new ArgumentException("Order does not exist");
        }
        if(selectedOrder.Status != OrderStatus.Rejected)
        {
            throw new InvalidOperationException($"Order status must be {OrderStatus.Rejected}, now it is {selectedOrder.Status}");
        }
        _db.Orders.Remove(selectedOrder);
        _db.SaveChanges();
    }
    public List<Order> GetCustomerOrders(int customerID, int pageNumber, int pageSize)
    {
        if(pageNumber <= 0)
        {
            throw new ArgumentException("PageID must be greater than 0");
        }
        if (pageSize <= 0)
        {
            throw new ArgumentException("Page size must be greater than 0");
        }
        return 
        _db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerID == customerID)
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.ID)
            .Skip((pageNumber -1) * pageSize)
            .Take(pageSize)
            .ToList();
    }
    public List<Order> GetOrdersByStatus(OrderStatus status, DateTimeOffset from, DateTimeOffset to)
    {
        if(from > to)
        {
            throw new ArgumentException("Gap start time is greater than the end");
        }
        return _db.Orders
        .AsNoTracking()
        .Where
        (
            o => o.Status == status
            && o.CreatedAt >= from
            && o.CreatedAt < to
        )
        .OrderByDescending(o => o.CreatedAt)
        .ThenBy(o => o.ID)
        .ToList();
    }
    public List<CustomerValueRow> GetCustomerValue()
    {
        string pathToSQL = Path.Combine(AppContext.BaseDirectory, "Sql", "CustomerValue.sql");
        string sql = File.ReadAllText(pathToSQL);
        return _db.Database
            .SqlQueryRaw<CustomerValueRow>(sql)
            .ToList();
    }
}