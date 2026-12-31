using System.Net.Http.Headers;
using CharacterCrucible.CoreApi.Tests.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace CharacterCrucible.CoreApi.Tests.Api;

/// <summary>The real Core API pipeline, in process, against a throwaway migrated Postgres. Shared by the class.</summary>
public sealed class CoreApiFixture : IAsyncLifetime
{
    private WebApplicationFactory<Program>? _factory;

    /// <summary>The database the app runs against, for arranging rows before a request.</summary>
    public PostgresFixture Postgres { get; } = new();

    /// <summary>Mints tokens the app accepts, in place of Entra.</summary>
    public TestTokens Tokens { get; } = new();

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
            .UseSetting("ConnectionStrings:CharacterCrucible", Postgres.ConnectionString)
            .UseSetting("AzureAd:TenantId", TestTokens.TenantId)
            .UseSetting("AzureAd:ClientId", TestTokens.ClientId)
            // Only the issuer and signing keys change. Audience, lifetime and role checks stay as Identity.Web set them.
            // Identity.Web's issuer validator fetches Entra's metadata on its own, so it is replaced with a fixed
            // issuer, and every configuration source is pinned, so no test touches the network.
            .ConfigureTestServices(services => services.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    var configuration = new OpenIdConnectConfiguration { Issuer = TestTokens.Issuer };
                    configuration.SigningKeys.Add(Tokens.SigningKey);
                    options.Configuration = configuration;
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                    options.TokenValidationParameters.ConfigurationManager = null;
                    options.TokenValidationParameters.IssuerValidator = null;
                    options.TokenValidationParameters.ValidIssuer = TestTokens.Issuer;
                })));

        // Start the app now, so a startup failure is reported once, by the fixture, not by every test.
        _ = _factory.Server;
    }

    /// <summary>A client that sends no token.</summary>
    public HttpClient CreateClient() => Factory.CreateClient();

    /// <summary>A client that sends the given token as its bearer.</summary>
    public HttpClient CreateClient(string bearerToken)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        return client;
    }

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
            Tokens.Dispose();
            await Postgres.DisposeAsync();
        }
    }
}
