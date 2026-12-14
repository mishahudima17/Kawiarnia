namespace KawiarniaApp;

// Używany wyłącznie w kompilacji OfflineDemo bez pakietu NuGet.
internal sealed class SqlStore(string connectionString) : ICafeStore
{
    private InvalidOperationException Unavailable() =>
        new(string.IsNullOrWhiteSpace(connectionString) ? "Brak konfiguracji SQL." :
            "Ta kompilacja demonstracyjna nie ma obsługi SQL Server. Zbuduj projekt bez opcji OfflineDemo.");

    public CafeSnapshot Read() => throw Unavailable();
    public void ChangeLine(int tableId, int productId, int delta) => throw Unavailable();
    public void Issue(int orderId) => throw Unavailable();
    public void Pay(int orderId, int methodId) => throw Unavailable();
    public void SaveProduct(MenuEdit product) => throw Unavailable();
    public bool DeleteProduct(int productId) => throw Unavailable();
}
