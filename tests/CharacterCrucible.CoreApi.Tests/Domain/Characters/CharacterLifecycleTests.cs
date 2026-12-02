using CharacterCrucible.CoreApi.Modules.Characters.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Exceptions;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.ValueObjects;
using Microsoft.Extensions.Time.Testing;
using static CharacterCrucible.CoreApi.Tests.Builders.TestCharacters;

namespace CharacterCrucible.CoreApi.Tests.Domain.Characters;

/// <summary>Guards on review and play status: approve, send back, ban, remove from and return to play.</summary>
public class CharacterLifecycleTests
{
    public static TheoryData<CharacterStatus> NotPendingApproval => StatusesExcept(CharacterStatus.PendingApproval);
    public static TheoryData<CharacterStatus> NotARemovalTarget =>
        StatusesExcept(CharacterStatus.Banned, CharacterStatus.Dead, CharacterStatus.Retired);

    [Fact]
    public void An_active_character_cannot_be_sent_back_and_stays_active()
    {
        var character = ACharacter().InStatus(CharacterStatus.Active).Build();

        var refused = Assert.Throws<CharacterRuleException>(() => character.SendBack("Needs a backstory."));

        Assert.Equal(CharacterRuleException.CharacterInvalidStatusCode, refused.Code);
        Assert.Equal(CharacterStatus.Active, character.Status);
    }

    [Fact]
    public void Approving_a_pending_character_makes_it_active()
    {
        var character = ACharacter().InStatus(CharacterStatus.PendingApproval).Build();

        character.Approve(Narrator, Clock());

        Assert.Equal(CharacterStatus.Active, character.Status);
    }

    [Theory]
    [MemberData(nameof(NotPendingApproval))]
    public void A_character_not_in_pending_approval_cannot_be_approved(CharacterStatus status)
    {
        var character = ACharacter().InStatus(status).Build();

        var refused = Assert.Throws<CharacterRuleException>(() => character.Approve(Narrator, Clock()));

        Assert.Equal(CharacterRuleException.CharacterInvalidStatusCode, refused.Code);
        Assert.Equal(status, character.Status);
    }

    [Fact]
    public void Approval_dates_every_ability_with_the_approval_time()
    {
        // A day after the character was created, so the creation date can't pass for the approval date.
        var approvalTime = Now.AddDays(1);
        var draft = ADraft().WithAbilities("riposte", "parry").Build();
        var character = ACharacter().InStatus(CharacterStatus.PendingApproval).WithSheet(draft).Build();

        character.Approve(Narrator, new FakeTimeProvider(approvalTime));

        Assert.Equal([new CharacterAbility("riposte", approvalTime), new CharacterAbility("parry", approvalTime)], character.Abilities);
    }

    [Fact]
    public void BanDraft_lands_in_DraftBanned()
    {
        var character = ACharacter().InStatus(CharacterStatus.PendingApproval).Build();

        character.BanDraft("Inappropriate content.");

        Assert.Equal(CharacterStatus.DraftBanned, character.Status);
    }

    [Fact]
    public void ReturnToPlay_refuses_a_DraftBanned_character()
    {
        var character = ACharacter().InStatus(CharacterStatus.DraftBanned).Build();

        var refused = Assert.Throws<CharacterRuleException>(() => character.ReturnToPlay(Narrator, "Appeal accepted.", Clock()));

        Assert.Equal(CharacterRuleException.CharacterInvalidStatusCode, refused.Code);
        Assert.Equal(CharacterStatus.DraftBanned, character.Status);
    }

    [Theory]
    [MemberData(nameof(NotARemovalTarget))]
    public void RemoveFromPlay_refuses_a_target_other_than_Banned_Dead_or_Retired(CharacterStatus target)
    {
        var character = ACharacter().InStatus(CharacterStatus.Active).Build();

        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => character.RemoveFromPlay(Narrator, target, "Left the campaign.", Clock()));

        Assert.Equal("status", refused.ParamName);
        Assert.Equal(CharacterStatus.Active, character.Status);
    }
}
