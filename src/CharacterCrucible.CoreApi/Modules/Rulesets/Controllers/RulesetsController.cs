using System.Diagnostics;

using Asp.Versioning;

using CharacterCrucible.CoreApi.Modules.Rulesets.Application.Interfaces;
using CharacterCrucible.CoreApi.Modules.Rulesets.Application.Models;
using CharacterCrucible.CoreApi.Modules.Rulesets.Authorization;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CharacterCrucible.CoreApi.Modules.Rulesets.Controllers;

/// <summary>Serves ruleset snapshots to the Rules service.</summary>
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/rulesets")]
[ApiController]
public class RulesetsController : ControllerBase
{
    private readonly ISnapshotService _snapshotService;

    public RulesetsController(ISnapshotService snapshotService)
    {
        _snapshotService = snapshotService;
    }

    /// <summary>The published content, byte for byte. Its hash and schema version travel in headers.</summary>
    [Authorize(Policy = Policies.SnapshotsRead)]
    [HttpGet("versions/{id:guid}/content")]
    public async Task<IActionResult> GetPublishedContent(Guid id, CancellationToken ct)
    {
        var result = await _snapshotService.GetContentAsync(id, ct);

        return result switch
        {
            SnapshotResult.Published published => PublishedSnapshot(published),
            SnapshotResult.Draft => Problem(statusCode: StatusCodes.Status404NotFound, detail: "The requested version is a draft and has not been published."),
            SnapshotResult.Unknown => Problem(statusCode: StatusCodes.Status404NotFound, detail: "The requested version does not exist."),
            _ => throw new UnreachableException("Unexpected SnapshotResult type."),
        };
    }

    private ContentResult PublishedSnapshot(SnapshotResult.Published p)
    {
        Response.Headers["Repr-Digest"] = $"sha-256=:{Convert.ToBase64String(Convert.FromHexString(p.ContentHash))}:";
        Response.Headers.ETag = $"\"{p.ContentHash}\"";
        Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Content(p.Content, $"application/vnd.character-crucible.ruleset+json; version={p.SchemaVersion}");
    }
}
