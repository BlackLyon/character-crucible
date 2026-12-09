namespace CharacterCrucible.CoreApi.Tests.Api.Routes;

/// <summary>The Rulesets endpoint paths the API tests call. One <c>*Routes</c> class per module.</summary>
/// <remarks>Test-only on purpose: sharing these with the controllers would let a route change pass every test.</remarks>
internal static class RulesetsRoutes
{
    public static string Snapshot(Guid versionId) => $"/v1/rulesets/versions/{versionId}/content";
}
