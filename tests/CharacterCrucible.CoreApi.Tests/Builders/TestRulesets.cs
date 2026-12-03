using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Entities;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.ValueObjects;
using Microsoft.Extensions.Time.Testing;

namespace CharacterCrucible.CoreApi.Tests.Builders;

/// <summary>
/// Where test rulesets, versions and definitions start: <see cref="ARuleset"/>,
/// <see cref="APublishedVersion"/>, and one factory per definition kind.
/// </summary>
internal static class TestRulesets
{
    /// <summary>Non-zero minutes and seconds, so a truncated timestamp can't pass by accident.</summary>
    public static readonly DateTimeOffset PublishedAt = new(2026, 2, 1, 9, 12, 44, TimeSpan.Zero);

    private static readonly CostRule AnyCost = new(CostOp.Flat, CostOperand.TargetRating, 1);

    /// <summary>A base ruleset with no versions.</summary>
    public static Ruleset ARuleset() => new("Test system", "A test system.", "Test publisher");

    /// <summary>Opens a draft on <paramref name="ruleset"/> and publishes it. Doesn't make it current.</summary>
    public static RulesetVersion APublishedVersion(Ruleset ruleset, int major = 1, int minor = 0) =>
        Published(ruleset, ruleset.CreateDraft(major, minor, RulesetVersionKind.Release));

    /// <summary><paramref name="draft"/>, published at <see cref="PublishedAt"/>. For a test that fills the draft first.</summary>
    public static RulesetVersion Published(Ruleset ruleset, RulesetVersion draft)
    {
        draft.Publish(ruleset.Name, ruleset.Publisher, new FakeTimeProvider(PublishedAt), Guid.CreateVersion7(), "{}");
        return draft;
    }

    // Guid.Empty: the version id is EF's to assign, and nothing in the domain reads it.

    /// <summary>A domain with no bands.</summary>
    public static DomainDefinition ADomain(string key = "might") =>
        new(Guid.Empty, key, key, "A test domain.", [], 0);

    /// <summary>An available Attribute rated 1–5 at a flat cost of 1, in no domain.</summary>
    public static TraitDefinition ATrait(string key = "strength") =>
        new(Guid.Empty, key, key, "A test trait.", TraitCategory.Attribute, null, 1, 5, AnyCost, 0, true);

    /// <summary>An available ability at a flat cost of 1, with no prerequisites and no approval needed.</summary>
    public static AbilityDefinition AnAbility(string key = "riposte") =>
        new(Guid.Empty, key, key, "A test ability.", AbilityDefinitionKind.Ability, AnyCost, false, [], 0, true);

    /// <summary>An available archetype that grants and modifies nothing.</summary>
    public static ArchetypeDefinition AnArchetype(string key = "duelist") =>
        new(Guid.Empty, key, key, "A test archetype.", [], [], [], 0, true);
}
