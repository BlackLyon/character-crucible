using CharacterCrucible.CoreApi.Modules.Rulesets.Application.Models;

namespace CharacterCrucible.CoreApi.Modules.Rulesets.Application.Interfaces;

/// <summary>Looks up a ruleset version's snapshot for the content endpoint.</summary>
public interface ISnapshotService
{
    Task<SnapshotResult> GetContentAsync(Guid id, CancellationToken ct);
}
