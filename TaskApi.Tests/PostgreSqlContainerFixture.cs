
public sealed class PostgreSqlContainerFixture : IAsyncLifetime
{
    public CustomWebApplicationFactory Factory { get; } = new();

    public Task InitializeAsync()
    {
        return Factory.InitializeDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
    }
}
