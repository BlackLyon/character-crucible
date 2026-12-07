using CharacterCrucible.CoreApi.Modules.Characters.Domain.Constants;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Entities;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Exceptions;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Inputs;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.ValueObjects;
using CharacterCrucible.CoreApi.Tests.Builders;
using static CharacterCrucible.CoreApi.Tests.Builders.TestCharacters;

namespace CharacterCrucible.CoreApi.Tests.Domain.Characters;

/// <summary>Guards on building and editing the sheet before approval.</summary>
public class CharacterDraftTests
{
    private static string OverLimit(int limit) => new('x', limit + 1);

    // Each case breaks one field of a valid sheet, with the parameter the refusal must name.
    private static readonly Dictionary<string, (Func<CharacterDraft, CharacterDraft> Break, string Param)> BadFields = new()
    {
        { "blank name", (d => d with { Name = "   " }, "Name") },
        { "name over the limit", (d => d with { Name = OverLimit(FieldLengths.Name) }, "Name") },
        { "blank race", (d => d with { Race = "   " }, "Race") },
        { "race over the limit", (d => d with { Race = OverLimit(FieldLengths.Race) }, "Race") },
        { "blank archetype", (d => d with { ArchetypeKey = "   " }, "ArchetypeKey") },
        { "archetype over the limit", (d => d with { ArchetypeKey = OverLimit(FieldLengths.Key) }, "ArchetypeKey") },
        { "age zero", (d => d with { Age = 0 }, "Age") },
        { "age below zero", (d => d with { Age = -1 }, "Age") },
        { "undefined sex", (d => d with { Sex = (CharacterSex)99 }, "Sex") },
        { "blank trait key", (d => d with { Traits = [new CharacterTrait("   ", 1)] }, "TraitKey") },
        { "trait key over the limit", (d => d with { Traits = [new CharacterTrait(OverLimit(FieldLengths.Key), 1)] }, "TraitKey") },
        { "same trait twice", (d => d with { Traits = [new CharacterTrait("wits", 1), new CharacterTrait("wits", 2)] }, "traits") },
        { "blank ability key", (d => d with { Abilities = [new CharacterAbility("   ", null)] }, "AbilityKey") },
        { "ability key over the limit", (d => d with { Abilities = [new CharacterAbility(OverLimit(FieldLengths.Key), null)] }, "AbilityKey") },
    };

    public static TheoryData<string> EveryBadField => new(BadFields.Keys);

    // Differs from ADraft() in every field, so a refused update that wrote any of them shows.
    private static CharacterDraft ADifferentSheet() =>
        ADraft().WithTraits(new CharacterTrait("wits", 3)).WithAbilities("parry").Build()
            with { Name = "Oren Vale", Sex = CharacterSex.Male, Race = "Elf", Age = 120, ArchetypeKey = "duelist" };

    private static void AssertSheetIs(CharacterDraft expected, Character character)
    {
        Assert.Equal((expected.Name, expected.Sex, expected.Race, expected.Age, expected.ArchetypeKey),
            (character.Name, character.Sex, character.Race, character.Age, character.ArchetypeKey));
        Assert.Equal(expected.Traits, character.Traits);
        Assert.Equal(expected.Abilities, character.Abilities);
    }

    [Fact]
    public void Updating_a_draft_replaces_the_whole_sheet()
    {
        var original = ADraft().WithAbilities("riposte").Build();
        var replacement = ADraft().WithTraits(new CharacterTrait("wits", 3)).Build();
        var character = ACharacter().WithSheet(original).Build();

        character.UpdateDraft(replacement);

        // Replaced, not merged: traits and abilities missing from the new sheet are gone.
        Assert.Equal(replacement.Traits, character.Traits);
        Assert.Empty(character.Abilities);
    }

    [Fact]
    public void A_character_cannot_be_created_without_an_owner()
    {
        var versionId = Guid.CreateVersion7();

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => new Character(Guid.Empty, versionId, ADraft().Build(), Clock()));

        Assert.Equal("ownerId", refused.ParamName);
    }
    [Fact]
    public void A_character_cannot_be_created_without_a_ruleset_version()
    {
        var ownerId = Guid.CreateVersion7();

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => new Character(ownerId, Guid.Empty, ADraft().Build(), Clock()));

        Assert.Equal("rulesetVersionId", refused.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Updating_a_draft_refuses_a_trait_rated_zero_or_below_and_keeps_the_sheet(int rating)
    {
        var original = ADraft().Build();
        var invalid = ADraft().WithTraits(new CharacterTrait("strength", rating)).Build();
        var character = ACharacter().WithSheet(original).Build();

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => character.UpdateDraft(invalid));

        Assert.Equal("Rating", refused.ParamName);
        Assert.Equal(original.Traits, character.Traits);
    }

    [Fact]
    public void Updating_a_draft_refuses_an_ability_that_already_has_an_acquired_date()
    {
        // Approval sets the date. A draft that brought its own could backdate an ability.
        var original = ADraft().WithAbilities("parry").Build();
        var dated = ADraft().WithDatedAbility("riposte", Now).Build();
        var character = ACharacter().WithSheet(original).Build();

        var refused = Assert.Throws<ArgumentException>(() => character.UpdateDraft(dated));

        Assert.Equal("abilities", refused.ParamName);
        Assert.Equal(original.Abilities, character.Abilities);
    }

    [Fact]
    public void Updating_a_draft_refuses_the_same_ability_twice()
    {
        var original = ADraft().WithAbilities("parry").Build();
        var duplicated = ADraft().WithAbilities("riposte", "riposte").Build();
        var character = ACharacter().WithSheet(original).Build();

        var refused = Assert.Throws<ArgumentException>(() => character.UpdateDraft(duplicated));

        Assert.Equal("abilities", refused.ParamName);
        Assert.Equal(original.Abilities, character.Abilities);
    }

    [Theory]
    [MemberData(nameof(NotDraft), MemberType = typeof(TestCharacters))]
    public void Updating_a_draft_refuses_a_character_not_in_Draft_and_keeps_the_sheet(CharacterStatus status)
    {
        var original = ADraft().WithAbilities("parry").Build();
        var replacement = ADraft().WithTraits(new CharacterTrait("wits", 3)).Build();
        var character = ACharacter().WithSheet(original).InStatus(status).Build();
        var traitsBefore = character.Traits.ToList();
        var abilitiesBefore = character.Abilities.ToList();

        var refused = Assert.Throws<CharacterRuleException>(() => character.UpdateDraft(replacement));

        Assert.Equal(CharacterRuleException.CharacterInvalidStatusCode, refused.Code);
        Assert.Equal(traitsBefore, character.Traits);
        Assert.Equal(abilitiesBefore, character.Abilities);
    }

    [Theory]
    [MemberData(nameof(EveryBadField))]
    public void Updating_a_draft_refuses_a_bad_field_and_keeps_the_sheet(string field)
    {
        var original = ADifferentSheet();
        var (breakField, param) = BadFields[field];
        var invalid = breakField(ADraft().Build());
        var character = ACharacter().WithSheet(original).Build();

        // ThrowsAny: a blank field is an ArgumentException, an out-of-range one its subclass ArgumentOutOfRangeException.
        var refused = Assert.ThrowsAny<ArgumentException>(() => character.UpdateDraft(invalid));

        Assert.Equal(param, refused.ParamName);
        AssertSheetIs(original, character);
    }

    [Fact]
    public void Updating_a_draft_refuses_a_missing_sheet_and_keeps_the_sheet()
    {
        var original = ADifferentSheet();
        var character = ACharacter().WithSheet(original).Build();

        var refused = Assert.Throws<ArgumentNullException>(() => character.UpdateDraft(null!));

        Assert.Equal("draft", refused.ParamName);
        AssertSheetIs(original, character);
    }

}
