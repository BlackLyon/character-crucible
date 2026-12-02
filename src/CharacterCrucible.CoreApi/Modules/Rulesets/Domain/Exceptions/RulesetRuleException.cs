using CharacterCrucible.CoreApi.SharedKernel;

namespace CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Exceptions;

/// <summary>The Rulesets module's rule refusals. Each factory pairs a code with its message.</summary>
public sealed class RulesetRuleException : DomainRuleException
{
    public const string DraftExistsCode = "ruleset.draft-exists";
    public const string VersionNotPublishedCode = "ruleset.version-not-published";
    public const string VersionNumberTakenCode = "ruleset.version-number-taken";
    public const string VersionPublishedCode = "ruleset.version-published";

    private RulesetRuleException(string code, string message) : base(code, message)
    {
    }

    public static RulesetRuleException DraftExists() =>
        new(DraftExistsCode, "This ruleset already has an open draft.");

    public static RulesetRuleException VersionNotPublished() =>
        new(VersionNotPublishedCode, "Only published versions can be set as the current version.");

    public static RulesetRuleException VersionNumberTaken(int major, int minor) =>
        new(VersionNumberTakenCode, $"A version with the number {major}.{minor} already exists.");

    public static RulesetRuleException VersionPublished() =>
        new(VersionPublishedCode, "The version has been published and can no longer be changed.");
}
