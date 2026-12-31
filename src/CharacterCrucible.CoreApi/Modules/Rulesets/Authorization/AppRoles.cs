namespace CharacterCrucible.CoreApi.Modules.Rulesets.Authorization;

/// <summary>App role values as Entra sends them in the token's roles claim. Must match the app registration.</summary>
internal static class AppRoles
{
    public const string SnapshotsRead = "Snapshots.Read";
}
