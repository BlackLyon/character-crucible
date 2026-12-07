using CharacterCrucible.CoreApi.Tests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CharacterCrucible.CoreApi.Tests.Api;

/// <summary>The real Core API pipeline, in process, against a throwaway migrated Postgres. Shared by the class.</summary>
public sealed class CoreApiFixture : IAsyncLifetime
{
    private WebApplicationFactory<Program>? _factory;

    /// <summary>The database the app runs against, for arranging rows before a request.</summary>
    public PostgresFixture Postgres { get; } = new();

    /// <summary>The app's own services, for asking it how it was configured.</summary>
    public IServiceProvider Services => Factory.Services;

    private WebApplicationFactory<Program> Factory =>
        _factory ?? throw new InvalidOperationException("The fixture has not been initialised.");

    public async ValueTask InitializeAsync()
    {
        await Postgres.InitializeAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            // Not Development, so appsettings.Development.json never loads. If the override below were
            // lost, startup fails rather than quietly using a developer's local database.
            .UseEnvironment("Testing")
            // UseSetting, not ConfigureAppConfiguration, which arrives too late: Program reads the connection string before Build().
            .UseSetting("ConnectionStrings:CharacterCrucible", Postgres.ConnectionString));

        // Start the app now, so a startup failure is reported once, by the fixture, not by every test.
        _ = _factory.Server;
    }

    public HttpClient CreateClient() => Factory.CreateClient();

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }
        }
        finally
        {
            await Postgres.DisposeAsync();
        }
    }
}
