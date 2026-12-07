using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Entities;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Exceptions;
using Microsoft.Extensions.Time.Testing;
using static CharacterCrucible.CoreApi.Tests.Builders.TestRulesets;

namespace CharacterCrucible.CoreApi.Tests.Domain.Rulesets;

/// <summary>Guards on a version's contents: editable while draft, frozen once published.</summary>
public class RulesetVersionTests
{
    /// <summary>What the published version holds, passed in so a remove never has to search for its target.</summary>
    public sealed record Existing(DomainDefinition Domain, TraitDefinition Trait, AbilityDefinition Ability, ArchetypeDefinition Archetype);

    // Keyed by name, so each case's test name reads as the call rather than a delegate dump.
    private static readonly Dictionary<string, Action<RulesetVersion, Existing>> Mutators = new()
    {
        { "AddDefinition(domain)", (v, _) => v.AddDefinition(ADomain("finesse")) },
        { "AddDefinition(trait)", (v, _) => v.AddDefinition(ATrait("wits")) },
        { "AddDefinition(ability)", (v, _) => v.AddDefinition(AnAbility("feint")) },
        { "AddDefinition(archetype)", (v, _) => v.AddDefinition(AnArchetype("brawler")) },
        { "RemoveDefinition(domain)", (v, e) => v.RemoveDefinition(e.Domain) },
        { "RemoveDefinition(trait)", (v, e) => v.RemoveDefinition(e.Trait) },
        { "RemoveDefinition(ability)", (v, e) => v.RemoveDefinition(e.Ability) },
        { "RemoveDefinition(archetype)", (v, e) => v.RemoveDefinition(e.Archetype) },
        { "UpdateReleaseNotes", (v, _) => v.UpdateReleaseNotes("Changed after publishing.") },
        { "Publish", (v, _) => v.Publish("Test system", "Test publisher", new FakeTimeProvider(PublishedAt.AddDays(1)), Guid.CreateVersion7(), "{\"changed\":true}") },
    };

    public static TheoryData<string> EveryMutator => new(Mutators.Keys);

    // Each case breaks one argument of a valid Publish, keyed by the parameter the refusal must name.
    private static readonly Dictionary<string, Action<RulesetVersion>> BadPublishes = new()
    {
        { "rulesetName", v => v.Publish("   ", "Test publisher", new FakeTimeProvider(PublishedAt), Guid.CreateVersion7(), "{}") },
        { "publisher", v => v.Publish("Test system", "   ", new FakeTimeProvider(PublishedAt), Guid.CreateVersion7(), "{}") },
        { "publishedContent", v => v.Publish("Test system", "Test publisher", new FakeTimeProvider(PublishedAt), Guid.CreateVersion7(), "   ") },
        { "timeProvider", v => v.Publish("Test system", "Test publisher", null!, Guid.CreateVersion7(), "{}") },
        { "publishedBy", v => v.Publish("Test system", "Test publisher", new FakeTimeProvider(PublishedAt), Guid.Empty, "{}") },
    };

    public static TheoryData<string> EveryBadPublish => new(BadPublishes.Keys);

    [Theory]
    [MemberData(nameof(EveryMutator))]
    public void A_published_version_refuses_every_mutator_and_stays_unchanged(string mutator)
    {
        var ruleset = ARuleset();
        var draft = ruleset.CreateDraft(1, 0, RulesetVersionKind.Release);
        var existing = new Existing(ADomain(), ATrait(), AnAbility(), AnArchetype());
        draft.AddDefinition(existing.Domain);
        draft.AddDefinition(existing.Trait);
        draft.AddDefinition(existing.Ability);
        draft.AddDefinition(existing.Archetype);
        draft.UpdateReleaseNotes("First release.");
        var published = Published(ruleset, draft);
        var publication = published.Publication;

        var refused = Assert.Throws<RulesetRuleException>(() => Mutators[mutator](published, existing));

        Assert.Equal(RulesetRuleException.VersionPublishedCode, refused.Code);
        Assert.Equal((1, 1, 1, 1),
            (published.DomainDefinitions.Count, published.TraitDefinitions.Count,
             published.AbilityDefinitions.Count, published.ArchetypeDefinitions.Count));
        Assert.Equal("First release.", published.ReleaseNotes);
        Assert.Same(publication, published.Publication);
    }

    [Fact]
    public void UpdateReleaseNotes_records_the_notes_on_a_draft()
    {
        var draft = ARuleset().CreateDraft(1, 0, RulesetVersionKind.Release);

        draft.UpdateReleaseNotes("Adds the duelist archetype.");

        Assert.Equal("Adds the duelist archetype.", draft.ReleaseNotes);
    }

    [Theory]
    [MemberData(nameof(EveryBadPublish))]
    public void Publish_refuses_a_blank_or_missing_argument_and_the_version_stays_a_draft(string param)
    {
        var draft = ARuleset().CreateDraft(1, 0, RulesetVersionKind.Release);

        var refused = Assert.ThrowsAny<ArgumentException>(() => BadPublishes[param](draft));

        Assert.Equal(param, refused.ParamName);
        Assert.Equal(RulesetVersionStatus.Draft, draft.Status);
        Assert.Null(draft.Publication);
    }
}
