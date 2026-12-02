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
}
