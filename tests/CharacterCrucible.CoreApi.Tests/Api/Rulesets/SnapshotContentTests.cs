using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.ValueObjects;
using CharacterCrucible.CoreApi.Tests.Api.Routes;
using CharacterCrucible.CoreApi.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CharacterCrucible.CoreApi.Tests.Api.Rulesets;

public class SnapshotContentTests(CoreApiFixture api) : IClassFixture<CoreApiFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Get_content_returns_the_published_bytes_unchanged()
    {
        var content = """
            { "Name": "Test Ruleset Version Content",
              "Description": "This is a test ruleset version content",
            "Traits": [ "Test Trait" ] }
            """;
        var contentBytes = Encoding.UTF8.GetBytes(content);
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct, content);
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);
        var bodyAsBytes = await response.Content.ReadAsByteArrayAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentBytes, bodyAsBytes);
    }

    [Fact]
    public async Task Get_content_sends_a_digest_that_matches_the_body()
    {
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct);
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);
        var body = await response.Content.ReadAsByteArrayAsync(Ct);
        var recomputedHash = Convert.ToBase64String(SHA256.HashData(body));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var digestHeader = response.Headers.TryGetValues("Repr-Digest", out var digestValues) ? digestValues.SingleOrDefault() : null;
        Assert.NotNull(digestHeader);
        Assert.Equal($"sha-256=:{recomputedHash}:", digestHeader);
    }

    [Fact]
    public async Task Get_content_names_the_schema_version_in_the_media_type()
    {
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct);
        var stored = await StoredPublicationAsync(versionId);
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var contentType = response.Content.Headers.ContentType;
        Assert.Equal("application/vnd.character-crucible.ruleset+json", contentType?.MediaType);
        Assert.Equal($"{stored.SchemaVersion}", contentType?.Parameters.SingleOrDefault(p => p.Name == "version")?.Value);
    }

    [Fact]
    public async Task Get_content_sends_the_hash_as_its_ETag()
    {
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct);
        var stored = await StoredPublicationAsync(versionId);
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // A strong validator: the quoted hash, with no W/ prefix.
        Assert.Equal(new EntityTagHeaderValue($"\"{stored.ContentHash}\""), response.Headers.ETag);
    }

    [Fact]
    public async Task Get_content_is_cached_privately_and_marked_immutable()
    {
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct);
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl.Private);
        Assert.Equal(TimeSpan.FromSeconds(31_536_000), cacheControl.MaxAge);
        Assert.Contains(cacheControl.Extensions, extension => extension.Name == "immutable");
    }

    // What Publish stored, so the headers are checked against the row, not a copy the test computed.
    private async Task<PublicationRecord> StoredPublicationAsync(Guid versionId)
    {
        await using var db = api.Postgres.NewContext();
        var version = await db.RulesetVersions.AsNoTracking().SingleAsync(v => v.Id == versionId, Ct);
        return version.Publication!;
    }
}
