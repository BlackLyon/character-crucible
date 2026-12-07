using System.Net;
using CharacterCrucible.CoreApi.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CharacterCrucible.CoreApi.Tests.Api;

/// <summary>Proves the fixture boots the real app against the test database, and that the database is ready.</summary>
public class HealthTests(CoreApiFixture api) : IClassFixture<CoreApiFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void The_app_runs_against_the_test_database()
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CharacterCrucibleDbContext>();

        // Health alone can't show this: any migrated database answers Healthy, including a developer's local one.
        Assert.Equal(api.Postgres.ConnectionString, db.Database.GetConnectionString());
    }

    [Fact]
    public async Task Ready_reports_healthy_against_the_migrated_test_database()
    {
        using var client = api.CreateClient();

        using var response = await client.GetAsync("/health/ready", Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.True(response.StatusCode == HttpStatusCode.OK && body == "Healthy", await DescribeHealthAsync());
    }

    // The endpoint says only "Unhealthy". This says which check failed, and why.
    private async Task<string> DescribeHealthAsync()
    {
        var report = await api.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(Ct);
        return string.Join("; ", report.Entries.Select(entry =>
            $"{entry.Key}: {entry.Value.Status} {entry.Value.Description} {entry.Value.Exception?.Message}".TrimEnd()));
    }
}
