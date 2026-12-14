using System.Data;
using Microsoft.Data.SqlClient;

namespace KawiarniaApp;

internal sealed class SqlStore(string connectionString) : ICafeStore
{
    private SqlConnection Connect()
    {
        var link = new SqlConnection(connectionString);
        try { link.Open(); return link; }
        catch { link.Dispose(); throw; }
    }

    public CafeSnapshot Read()
    {
        using var link = Connect();
        using var transaction = link.BeginTransaction(IsolationLevel.Snapshot);
        using var command = new SqlCommand("""
            SELECT t.Id,r.Name,t.Seats FROM dbo.CafeTables t JOIN dbo.Rooms r ON r.Id=t.RoomId ORDER BY r.Id,t.Id;
            SELECT Id,NamePl,NameUk,IsDrink FROM dbo.Categories ORDER BY Id;
            SELECT p.Id,p.CategoryId,p.NamePl,p.NameUk,p.Price,p.Active,c.IsDrink
            FROM dbo.Products p JOIN dbo.Categories c ON c.Id=p.CategoryId ORDER BY p.CategoryId,p.Id;
            SELECT Id,TableId,OpenedAt FROM dbo.Orders ORDER BY Id;
            SELECT OrderId,ProductId,NamePl,NameUk,Quantity,UnitPrice FROM dbo.OrderLines ORDER BY OrderId,ProductId;
            SELECT b.OrderId,b.Id,b.IssuedAt,b.Total,p.PaidAt,p.MethodId
            FROM dbo.Bills b LEFT JOIN dbo.Payments p ON p.BillId=b.Id;
            SELECT Id,NamePl,NameUk FROM dbo.PaymentMethods ORDER BY Id;
            """, link, transaction);
        var tables = new List<CafeTable>();
        var categories = new List<MenuCategory>();
        var products = new List<MenuProduct>();
        var orders = new Dictionary<int, CafeOrder>();
        var methods = new List<PaymentMethod>();
        using (var data = command.ExecuteReader())
        {
            while (data.Read()) tables.Add(new(data.GetInt32(0), data.GetString(1), data.GetInt32(2)));
            data.NextResult();
            while (data.Read()) categories.Add(new(data.GetInt32(0), data.GetString(1), data.GetString(2), data.GetBoolean(3)));
            data.NextResult();
            while (data.Read())
                products.Add(data.GetBoolean(6)
                    ? new Drink(data.GetInt32(0), data.GetInt32(1), data.GetString(2), data.GetString(3), data.GetDecimal(4), data.GetBoolean(5))
                    : new Food(data.GetInt32(0), data.GetInt32(1), data.GetString(2), data.GetString(3), data.GetDecimal(4), data.GetBoolean(5)));
            data.NextResult();
            while (data.Read()) orders.Add(data.GetInt32(0), new(data.GetInt32(0), data.GetInt32(1), data.GetDateTime(2)));
            data.NextResult();
            while (data.Read())
                if (orders.TryGetValue(data.GetInt32(0), out var order))
                    order.AddLine(new(data.GetInt32(1), data.GetString(2), data.GetString(3), data.GetInt32(4), data.GetDecimal(5)));
            data.NextResult();
            while (data.Read())
                if (orders.TryGetValue(data.GetInt32(0), out var order))
                    order.SetReceipt(new(data.GetInt32(1), data.GetDateTime(2), data.GetDecimal(3),
                        data.IsDBNull(4) ? null : data.GetDateTime(4), data.IsDBNull(5) ? null : data.GetInt32(5)));
            data.NextResult();
            while (data.Read()) methods.Add(new(data.GetInt32(0), data.GetString(1), data.GetString(2)));
        }
        transaction.Commit();
        return new(tables, categories, products, orders.Values.ToList(), methods);
    }

    public void ChangeLine(int tableId, int productId, int delta) =>
        Execute("dbo.ChangeOrderLine", Number("@TableId", tableId), Number("@ProductId", productId), Number("@Delta", delta));

    public void Issue(int orderId) => Execute("dbo.IssueBill", Number("@OrderId", orderId));

    public void Pay(int orderId, int methodId) => Execute("dbo.PayBill", Number("@OrderId", orderId), Number("@MethodId", methodId));

    public void SaveProduct(MenuEdit product) => Execute("dbo.SaveProduct",
        Number("@Id", product.Id), Number("@CategoryId", product.CategoryId),
        new SqlParameter("@NamePl", SqlDbType.NVarChar, 100) { Value = product.Polish },
        new SqlParameter("@NameUk", SqlDbType.NVarChar, 100) { Value = product.Ukrainian },
        new SqlParameter("@Price", SqlDbType.Decimal) { Value = product.Price, Precision = 10, Scale = 2 },
        new SqlParameter("@Active", SqlDbType.Bit) { Value = product.Active });

    public bool DeleteProduct(int productId) => Convert.ToBoolean(Execute("dbo.DeleteProduct", Number("@Id", productId)));

    private static SqlParameter Number(string name, int value) => new(name, SqlDbType.Int) { Value = value };

    private object? Execute(string name, params SqlParameter[] parameters)
    {
        using var link = Connect();
        using var command = new SqlCommand(name, link) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddRange(parameters);
        return command.ExecuteScalar();
    }
}
