using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Exceptions;
using static CharacterCrucible.CoreApi.Tests.Builders.TestRulesets;

namespace CharacterCrucible.CoreApi.Tests.Domain.Rulesets;

/// <summary>Guards on opening a draft: one open draft at a time, and no reused version number.</summary>
public class RulesetDraftTests
{
    [Fact]
    public void CreateDraft_refuses_a_second_open_draft()
    {
        var ruleset = ARuleset();
        var open = ruleset.CreateDraft(1, 0, RulesetVersionKind.Release);

        // 1.1 is unused, so only the one-draft rule can refuse it.
        var refused = Assert.Throws<RulesetRuleException>(() => ruleset.CreateDraft(1, 1, RulesetVersionKind.Release));

        Assert.Equal(RulesetRuleException.DraftExistsCode, refused.Code);
        Assert.Same(open, Assert.Single(ruleset.Versions));
    }

    [Fact]
    public void CreateDraft_refuses_a_version_number_already_used()
    {
        var ruleset = ARuleset();
        // Published, so no draft is open and only the number rule can refuse it.
        var published = APublishedVersion(ruleset, 1, 0);

        var refused = Assert.Throws<RulesetRuleException>(() => ruleset.CreateDraft(1, 0, RulesetVersionKind.Release));

        Assert.Equal(RulesetRuleException.VersionNumberTakenCode, refused.Code);
        Assert.Same(published, Assert.Single(ruleset.Versions));
    }

    [Fact]
    public void CreateDraft_accepts_a_new_major_with_a_used_minor()
    {
        var ruleset = ARuleset();
        APublishedVersion(ruleset, 1, 0);

        // The number rule compares major and minor together; one half alone would refuse 2.0.
        var draft = ruleset.CreateDraft(2, 0, RulesetVersionKind.Release);

        Assert.Equal("2.0", draft.GetVersionString());
        Assert.Equal(2, ruleset.Versions.Count);
    }

    [Theory]
    [InlineData(0, 0, "majorVersion")]
    [InlineData(-1, 0, "majorVersion")]
    [InlineData(1, -1, "minorVersion")]
    public void CreateDraft_refuses_a_version_number_out_of_range_and_opens_nothing(int major, int minor, string param)
    {
        var ruleset = ARuleset();

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => ruleset.CreateDraft(major, minor, RulesetVersionKind.Release));

        Assert.Equal(param, refused.ParamName);
        Assert.Empty(ruleset.Versions);
    }
}
