namespace KawiarniaApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var connection = Environment.GetEnvironmentVariable("KAWIARNIA_SQL");
        ICafeStore store = string.IsNullOrWhiteSpace(connection) ? new DemoStore() : new SqlStore(connection);
        Application.Run(new DashboardForm(store, store is DemoStore));
    }
}
