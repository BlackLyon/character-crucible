using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.ValueObjects;
using CharacterCrucible.CoreApi.Tests.Api.Routes;
using CharacterCrucible.CoreApi.Tests.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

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
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);
        var bodyAsBytes = await response.Content.ReadAsByteArrayAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentBytes, bodyAsBytes);
    }

    [Fact]
    public async Task Get_content_sends_a_digest_that_matches_the_body()
    {
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct);
        using var client = ReaderClient();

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
        using var client = ReaderClient();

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
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // A strong validator: the quoted hash, with no W/ prefix.
        Assert.Equal(new EntityTagHeaderValue($"\"{stored.ContentHash}\""), response.Headers.ETag);
    }

    [Fact]
    public async Task Get_content_is_cached_privately_and_marked_immutable()
    {
        var versionId = await PublishedVersions.SaveAsync(api.Postgres, Ct);
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl.Private);
        Assert.Equal(TimeSpan.FromSeconds(31_536_000), cacheControl.MaxAge);
        Assert.Contains(cacheControl.Extensions, extension => extension.Name == "immutable");
    }

    [Fact]
    public async Task An_unknown_version_returns_404_naming_it()
    {
        var versionId = Guid.NewGuid();
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.NotNull(details);
        Assert.Contains("does not exist", details.Detail);
    }

    [Fact]
    public async Task A_draft_version_returns_404_saying_it_is_not_published()
    {
        var versionId = await PublishedVersions.SaveDraftAsync(api.Postgres, Ct);
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.NotNull(details);
        Assert.Contains("draft", details.Detail);
    }

    // The guid constraint means no route matches, so the fallback policy refuses even a reader: 403, not 404.
    // Without the constraint the action would run, binding would fail, and the answer would be a 400.
    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("12345")]
    [InlineData("0193e2b4-7c1a-7000-8000-00000000000")]
    public async Task A_malformed_id_matches_no_route_and_is_refused(string malformedId)
    {
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(malformedId), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_not_found_response_carries_a_traceId()
    {
        var versionId = Guid.NewGuid();
        using var client = ReaderClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(versionId), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.NotNull(details);
        Assert.True(details.Extensions.TryGetValue("traceId", out var traceId), "The body has no traceId.");
        Assert.False(string.IsNullOrWhiteSpace(traceId?.ToString()), "The traceId is blank.");
    }

    [Fact]
    public async Task A_request_without_a_token_is_refused_with_401()
    {
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_for_another_audience_is_refused_with_401()
    {
        var tokenForAnotherAudience = api.Tokens.Mint(["Snapshots.Read"], audience: "44444444-4444-4444-4444-444444444444");
        using var client = api.CreateClient(tokenForAnotherAudience);

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_is_refused_with_401()
    {
        // Ten minutes past expiry, beyond the five minutes of clock skew the validator allows.
        var expiredToken = api.Tokens.Mint(["Snapshots.Read"], expires: DateTime.UtcNow.AddMinutes(-10));
        using var client = api.CreateClient(expiredToken);

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_signed_by_another_key_is_refused_with_401()
    {
        // Same key id as the trusted key, so the signature itself is checked, not just the key lookup.
        using var strangersRsa = RSA.Create(2048);
        var strangersKey = new RsaSecurityKey(strangersRsa) { KeyId = api.Tokens.SigningKey.KeyId };
        var forgedToken = api.Tokens.Mint(["Snapshots.Read"], signingKey: strangersKey);
        using var client = api.CreateClient(forgedToken);

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_without_the_snapshot_role_is_refused_with_403()
    {
        var tokenWithoutSnapshotRole = api.Tokens.Mint(["Snapshots.Write"]);
        using var client = api.CreateClient(tokenWithoutSnapshotRole);

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // The challenge header tells a client how to authenticate. JwtBearer adds it by default, so a custom
    // challenge or a reordered pipeline could drop it, or the body, while the status stays 401.
    [Fact]
    public async Task A_refusal_for_no_token_carries_problem_details_and_a_bearer_challenge()
    {
        using var client = api.CreateClient();

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, challenge => challenge.Scheme == "Bearer");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var details = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal((int)HttpStatusCode.Unauthorized, details?.Status);
    }

    [Fact]
    public async Task A_refusal_for_a_missing_role_carries_problem_details()
    {
        using var client = api.CreateClient(api.Tokens.Mint(["Snapshots.Write"]));

        using var response = await client.GetAsync(RulesetsRoutes.Snapshot(Guid.NewGuid()), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var details = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal((int)HttpStatusCode.Forbidden, details?.Status);
    }

    // The role's value as Entra sends it. A literal, so renaming the constant can't silently change the contract.
    private HttpClient ReaderClient() => api.CreateClient(api.Tokens.Mint(["Snapshots.Read"]));

    // What Publish stored, so the headers are checked against the row, not a copy the test computed.
    private async Task<PublicationRecord> StoredPublicationAsync(Guid versionId)
    {
        await using var db = api.Postgres.NewContext();
        var version = await db.RulesetVersions.AsNoTracking().SingleAsync(v => v.Id == versionId, Ct);
        return version.Publication!;
    }
}
