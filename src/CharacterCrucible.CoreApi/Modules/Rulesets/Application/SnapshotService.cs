using CharacterCrucible.CoreApi.Modules.Rulesets.Application.Interfaces;
using CharacterCrucible.CoreApi.Modules.Rulesets.Application.Models;
using CharacterCrucible.CoreApi.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CharacterCrucible.CoreApi.Modules.Rulesets.Application;

/// <summary>Finds a ruleset version and, if it's published, its frozen content.</summary>
public class SnapshotService : ISnapshotService
{
    private readonly CharacterCrucibleDbContext _dbContext;

    public SnapshotService(CharacterCrucibleDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SnapshotResult> GetContentAsync(Guid id, CancellationToken ct)
    {
        var result = await _dbContext.RulesetVersions.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

        return result switch
        {
            null => new SnapshotResult.Unknown(),
            { Publication: { } p } => new SnapshotResult.Published(p.PublishedContent, p.ContentHash, p.SchemaVersion),
            _ => new SnapshotResult.Draft(),
        };
    }
}
