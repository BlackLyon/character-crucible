using CharacterCrucible.CoreApi.Modules.Characters.Domain.Constants;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Exceptions;
using static CharacterCrucible.CoreApi.Tests.Builders.TestCharacters;

namespace CharacterCrucible.CoreApi.Tests.Domain.Characters;

/// <summary>Guards on granting XP.</summary>
public class CharacterXpTests
{
    [Fact]
    public void A_character_not_yet_in_play_cannot_be_granted_xp_and_keeps_its_balances()
    {
        var character = ACharacter().InStatus(CharacterStatus.PendingApproval).Build();

        var refused = Assert.Throws<CharacterRuleException>(() => character.GrantXp(Narrator, 5, "Session award", Clock()));

        Assert.Equal(CharacterRuleException.CharacterInvalidStatusCode, refused.Code);
        Assert.Equal((0, 0), (character.TotalEarnedXp, character.UnspentXp));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GrantXp_refuses_an_amount_of_zero_or_below_and_keeps_the_balances(int amount)
    {
        var character = ACharacter().InStatus(CharacterStatus.Active).WithXp(10).Build();
        var before = (character.TotalEarnedXp, character.UnspentXp);

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => character.GrantXp(Narrator, amount, "Session award", Clock()));

        Assert.Equal("amount", refused.ParamName);
        Assert.Equal(before, (character.TotalEarnedXp, character.UnspentXp));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GrantXp_refuses_a_blank_reason_and_keeps_the_balances(string reason)
    {
        var character = ACharacter().InStatus(CharacterStatus.Active).WithXp(10).Build();
        var before = (character.TotalEarnedXp, character.UnspentXp);

        var refused = Assert.Throws<ArgumentException>(() => character.GrantXp(Narrator, 5, reason, Clock()));

        Assert.Equal("reason", refused.ParamName);
        Assert.Equal(before, (character.TotalEarnedXp, character.UnspentXp));
    }

    [Fact]
    public void GrantXp_refuses_a_reason_over_the_limit_and_keeps_the_balances()
    {
        var character = ACharacter().InStatus(CharacterStatus.Active).WithXp(10).Build();
        var before = (character.TotalEarnedXp, character.UnspentXp);
        var overLimit = new string('x', FieldLengths.Reason + 1);

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => character.GrantXp(Narrator, 5, overLimit, Clock()));

        Assert.Equal("reason", refused.ParamName);
        Assert.Equal(before, (character.TotalEarnedXp, character.UnspentXp));
    }
}
