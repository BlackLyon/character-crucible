namespace CharacterCrucible.CoreApi.Modules.Rulesets.Application.Models;

/// <summary>What a snapshot lookup found: published content, a draft, or no such version.</summary>
public abstract record SnapshotResult
{
    private SnapshotResult() { }   // closes it: only the nested types below can derive
    public sealed record Published(string Content, string ContentHash, int SchemaVersion) : SnapshotResult;
    public sealed record Draft : SnapshotResult;
    public sealed record Unknown : SnapshotResult;
}
