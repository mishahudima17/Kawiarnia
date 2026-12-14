namespace KawiarniaApp;

internal sealed class DemoStore : ICafeStore
{
    private readonly List<CafeTable> tables = Enumerable.Range(1, 9)
        .Select(number => new CafeTable(number, number <= 6 ? "Sala główna" : "Taras", number % 3 == 0 ? 2 : 4)).ToList();
    private readonly List<MenuCategory> categories =
        [new(1, "Kawa", "Кава", true), new(2, "Napoje", "Напої", true), new(3, "Desery", "Десерти", false)];
    private readonly List<MenuProduct> products =
    [
        new Drink(1, 1, "Espresso", "Еспресо", 9, true),
        new Drink(2, 1, "Cappuccino", "Капучино", 14, true),
        new Drink(3, 1, "Latte", "Лате", 16, true),
        new Drink(4, 2, "Herbata miętowa", "М’ятний чай", 12, true),
        new Food(5, 3, "Sernik", "Сирник", 16, true),
        new Food(6, 3, "Szarlotka", "Яблучний пиріг", 15, true)
    ];
    private readonly List<CafeOrder> orders = [];
    private readonly List<PaymentMethod> methods = [new(1, "Gotówka", "Готівка"), new(2, "Karta", "Картка")];
    private int nextOrder = 1048;
    private int nextReceipt = 1;
    private int nextProduct = 7;

    public DemoStore()
    {
        ChangeLine(1, 2, 1);
        ChangeLine(1, 2, 1);
        ChangeLine(1, 5, 1);
        ChangeLine(1, 4, 1);
        ChangeLine(4, 1, 1);
        ChangeLine(8, 3, 1);
    }

    public CafeSnapshot Read() => new(tables, categories, products, orders, methods);

    public void ChangeLine(int tableId, int productId, int delta)
    {
        var product = products.Single(x => x.Id == productId);
        var order = orders.SingleOrDefault(x => x.TableId == tableId && !x.Closed);
        if (delta > 0 && !product.Active) throw new InvalidOperationException("PRODUCT_UNAVAILABLE");
        if (order == null && delta < 0) return;
        if (order == null)
        {
            order = new(nextOrder++, tableId, DateTime.Now);
            orders.Add(order);
        }
        order.Change(product, delta);
        if (order.Lines.Count == 0) orders.Remove(order);
    }

    public void Issue(int orderId)
    {
        var order = orders.Single(x => x.Id == orderId);
        if (order.Receipt != null || order.Lines.Count == 0) throw new InvalidOperationException("ORDER_LOCKED");
        order.SetReceipt(new(nextReceipt++, DateTime.Now, order.Total, null, null));
    }

    public void Pay(int orderId, int methodId)
    {
        var order = orders.Single(x => x.Id == orderId);
        var receipt = order.Receipt ?? throw new InvalidOperationException("ORDER_LOCKED");
        if (order.Closed || !methods.Any(x => x.Id == methodId)) throw new InvalidOperationException("ORDER_LOCKED");
        order.SetReceipt(receipt with { PaidAt = DateTime.Now, MethodId = methodId });
    }

    public void SaveProduct(MenuEdit product)
    {
        var category = categories.Single(x => x.Id == product.CategoryId);
        int id = product.Id == 0 ? nextProduct++ : product.Id;
        MenuProduct item = category.IsDrink
            ? new Drink(id, category.Id, product.Polish, product.Ukrainian, product.Price, product.Active)
            : new Food(id, category.Id, product.Polish, product.Ukrainian, product.Price, product.Active);
        int index = products.FindIndex(x => x.Id == id);
        if (index < 0) products.Add(item);
        else products[index] = item;
    }

    public bool DeleteProduct(int productId)
    {
        if (orders.Any(order => order.Lines.Any(line => line.ProductId == productId)))
        {
            var item = products.Single(x => x.Id == productId);
            SaveProduct(new(item.Id, item.CategoryId, item.Polish, item.Ukrainian, item.Price, false));
            return false;
        }
        products.RemoveAll(x => x.Id == productId);
        return true;
    }
}
