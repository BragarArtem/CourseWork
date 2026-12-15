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
            throw new ValidationException("Items", "Items list must not be empty");
        }
        var seen = new HashSet<int>();
        foreach(var line in request.Items)
        {
            if(line.Quantity <= 0)
            {
                throw new ValidationException("Quantity", " Item quantity must be greater than 0");
            }
            if (!seen.Add(line.IngredientID)) 
            {
                throw new ValidationException("IngredientID", $"Ingredient {line.IngredientID} is listed more than once");
            }
        }
        bool exists = _db.Customers.Any(c => c.ID == request.CustomerID);
        if (!exists)
        {
            throw new NotFoundException("Customer", $"Customer {request.CustomerID} wasnt found");
        }
        List<int> ids = request.Items.Select(line => line.IngredientID).ToList();
        var found = _db.Ingredients
            .Where(i => ids.Contains(i.ID) && i.DeletedAt == null)
            .ToList();
        if(ids.Count != found.Count)
        {
            throw new ValidationException("IngredientID", $"Ingredients not exist or was archieved: {ids.Count - found.Count}");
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
        try
        {
            _db.SaveChanges();
            tx.Commit();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionMapper.Map(ex, "Order");
        }
        var created = _db.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Ingredient)
            .Single(o => o.ID == order.ID);
        return created;
    }
    public Order ChangeStatus(int orderID, OrderStatus newStatus, uint expectedVersion)
    {
        var loadedOrder = _db.Orders
        .IgnoreQueryFilters()
        .Include(o => o.Items)
            .ThenInclude(items => items.Ingredient)
        .SingleOrDefault(o => o.ID == orderID);

        if(loadedOrder == null)
        {
            throw new NotFoundException("Order", $"Order {orderID} wasnt found");
        }
        if(!OrderStatusRules.CanMove(loadedOrder.Status, newStatus))
        {
            throw new ConflictException("Order", $"move order status from {loadedOrder.Status} to {newStatus} is forbidden");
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
            throw new ConflictException("Order", $"Order {orderID} status has been changed after it was read for the last time");
        }
        catch(DbUpdateException ex)
        {
            throw DbExceptionMapper.Map(ex, "Order");
        }
        return loadedOrder;
    }
    public void DeleteOrder(int orderID)
    {
        var selectedOrder = _db.Orders.SingleOrDefault(o => o.ID == orderID);
        if(selectedOrder == null)
        {
            throw new NotFoundException("Order", $"Order {orderID} was not found");
        }
        if(selectedOrder.Status != OrderStatus.Rejected)
        {
            throw new ConflictException("Order", $"Order status must be {OrderStatus.Rejected} to be deleted");
        }
        _db.Orders.Remove(selectedOrder);
        try
        {
            _db.SaveChanges();
        }
        catch(DbUpdateException ex)
        {
            throw DbExceptionMapper.Map(ex, "Order");
        }
        
    }
    public List<Order> GetCustomerOrders(int customerID, int pageNumber, int pageSize, OrderStatus? status = null)
    {
        if(pageNumber <= 0)
        {
            throw new ValidationException("pageNumber", "page number must be greater than 0");
        }
        if (pageSize <= 0)
        {
            throw new ValidationException("pageSize", "Page size must be greater than 0");
        }
        var query = _db.Orders
        .AsNoTracking()
        .Where(o => o.CustomerID == customerID);
        if(status != null)
        {
            query = query.Where(o => o.Status == status);
        }
        return query
        .OrderByDescending(o => o.CreatedAt)
        .ThenBy(o => o.ID)
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToList();
    }
    public List<Order> GetOrdersWithCustomer(int pageNumber, int pageSize)
    {
        if(pageNumber <= 0)
        {
            throw new ValidationException("pageNumber", "Page number must be grater than 0");
        }
        if(pageSize <= 0)
        {
            throw new ValidationException("pageSize", "Page size must be grater than 0");
        }
        return _db.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.ID)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }
    public List<Order> GetOrdersByStatus(OrderStatus status, DateTimeOffset from, DateTimeOffset to)
    {
        if(from > to)
        {
            throw new ValidationException("from"," Gap start time is greater than the end");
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