using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Exceptions;
using static CharacterCrucible.CoreApi.Tests.Builders.TestRulesets;

namespace CharacterCrucible.CoreApi.Tests.Domain.Rulesets;

/// <summary>Guards on which version is in force. Each starts with 1.0 current, so a write that got through would show.</summary>
public class RulesetCurrentVersionTests
{
    [Fact]
    public void SetCurrentVersion_refuses_a_version_from_another_ruleset()
    {
        var ruleset = ARuleset();
        var current = APublishedVersion(ruleset);
        ruleset.SetCurrentVersion(current);
        // Published, so only the membership check can refuse it.
        var foreign = APublishedVersion(ARuleset());

        Assert.Throws<InvalidOperationException>(() => ruleset.SetCurrentVersion(foreign));

        Assert.Same(current, ruleset.CurrentVersion);
    }

    [Fact]
    public void SetCurrentVersion_refuses_a_draft_version()
    {
        var ruleset = ARuleset();
        var current = APublishedVersion(ruleset);
        ruleset.SetCurrentVersion(current);
        var draft = ruleset.CreateDraft(1, 1, RulesetVersionKind.Release);

        var refused = Assert.Throws<RulesetRuleException>(() => ruleset.SetCurrentVersion(draft));

        Assert.Equal(RulesetRuleException.VersionNotPublishedCode, refused.Code);
        Assert.Same(current, ruleset.CurrentVersion);
    }
}
