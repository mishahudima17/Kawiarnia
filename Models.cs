namespace KawiarniaApp;

internal sealed record CafeTable(int Id, string Room, int Seats);

internal sealed record MenuCategory(int Id, string Polish, string Ukrainian, bool IsDrink)
{
    public override string ToString() => Polish;
}

internal abstract record MenuProduct(int Id, int CategoryId, string Polish, string Ukrainian, decimal Price, bool Active)
{
    public abstract string Symbol { get; }
    public string Name(bool ukrainian) => ukrainian ? Ukrainian : Polish;
}

internal sealed record Drink(int Key, int Category, string Pl, string Uk, decimal Amount, bool Available)
    : MenuProduct(Key, Category, Pl, Uk, Amount, Available)
{
    public override string Symbol => "☕";
}

internal sealed record Food(int Key, int Category, string Pl, string Uk, decimal Amount, bool Available)
    : MenuProduct(Key, Category, Pl, Uk, Amount, Available)
{
    public override string Symbol => "◇";
}

internal sealed record OrderLine(int ProductId, string Polish, string Ukrainian, int Quantity, decimal UnitPrice)
{
    public decimal Total => Quantity * UnitPrice;
}

internal sealed class CafeOrder(int id, int tableId, DateTime openedAt)
{
    private readonly List<OrderLine> lines = [];
    public int Id { get; } = id;
    public int TableId { get; } = tableId;
    public DateTime OpenedAt { get; } = openedAt;
    public IReadOnlyList<OrderLine> Lines => lines.AsReadOnly();
    public decimal Total => lines.Sum(line => line.Total);
    public Receipt? Receipt { get; private set; }
    public bool Closed => Receipt?.PaidAt != null;

    public void AddLine(OrderLine line) => lines.Add(line);
    public void SetReceipt(Receipt receipt) => Receipt = receipt;

    public void Change(MenuProduct product, int delta)
    {
        if (Receipt != null) throw new InvalidOperationException("ORDER_LOCKED");
        int index = lines.FindIndex(line => line.ProductId == product.Id);
        if (index < 0 && delta > 0) lines.Add(new(product.Id, product.Polish, product.Ukrainian, 1, product.Price));
        if (index < 0) return;
        var line = lines[index];
        int quantity = line.Quantity + delta;
        if (quantity > 999) throw new InvalidOperationException("QUANTITY_LIMIT");
        if (quantity <= 0) lines.RemoveAt(index);
        else lines[index] = line with { Quantity = quantity };
    }
}

internal sealed record Receipt(int Id, DateTime IssuedAt, decimal Total, DateTime? PaidAt, int? MethodId);
internal sealed record PaymentMethod(int Id, string Polish, string Ukrainian);
internal sealed record MenuEdit(int Id, int CategoryId, string Polish, string Ukrainian, decimal Price, bool Active);
internal sealed record CafeSnapshot(
    IReadOnlyList<CafeTable> Tables, IReadOnlyList<MenuCategory> Categories, IReadOnlyList<MenuProduct> Products,
    IReadOnlyList<CafeOrder> Orders, IReadOnlyList<PaymentMethod> Methods);

internal interface ICafeStore
{
    CafeSnapshot Read();
    void ChangeLine(int tableId, int productId, int delta);
    void Issue(int orderId);
    void Pay(int orderId, int methodId);
    void SaveProduct(MenuEdit product);
    bool DeleteProduct(int productId);
}
