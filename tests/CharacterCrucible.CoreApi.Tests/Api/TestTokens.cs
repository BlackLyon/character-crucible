using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CharacterCrucible.CoreApi.Tests.Api;

/// <summary>Mints app-only tokens shaped like Entra's, signed with a key only the test host trusts.</summary>
public sealed class TestTokens : IDisposable
{
    // Entra-shaped values. The fixture hands the tenant and client id to the app as its AzureAd settings,
    // so the audience the app expects comes from the same config path production uses.
    public const string TenantId = "11111111-1111-1111-1111-111111111111";
    public const string ClientId = "22222222-2222-2222-2222-222222222222";
    public const string Issuer = $"https://login.microsoftonline.com/{TenantId}/v2.0";

    private readonly RSA _rsa = RSA.Create(2048);

    public TestTokens() => SigningKey = new RsaSecurityKey(_rsa) { KeyId = "test-signing-key" };

    /// <summary>The key the test host swaps in for Entra's published keys.</summary>
    public SecurityKey SigningKey { get; }

    /// <summary>A token carrying the given app roles, valid for this API unless a parameter says otherwise.</summary>
    public string Mint(
        IEnumerable<string> roles,
        string audience = ClientId,
        DateTime? expires = null,
        SecurityKey? signingKey = null)
    {
        var now = DateTime.UtcNow;
        var expiry = expires ?? now.AddMinutes(10);
        // Identity.Web picks the expected audience by token version, so ver must be there as Entra sends it.
        var claims = new List<Claim> { new("ver", "2.0"), new("tid", TenantId), new("azp", "33333333-3333-3333-3333-333333333333") };
        claims.AddRange(roles.Select(role => new Claim("roles", role)));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            // An expired token still needs NotBefore and IssuedAt earlier than its expiry to be well formed.
            NotBefore = expiry < now ? expiry.AddMinutes(-10) : now,
            IssuedAt = expiry < now ? expiry.AddMinutes(-10) : now,
            Expires = expiry,
            SigningCredentials = new SigningCredentials(signingKey ?? SigningKey, SecurityAlgorithms.RsaSha256),
        });
    }

    public void Dispose() => _rsa.Dispose();
}
