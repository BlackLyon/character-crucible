using CharacterCrucible.CoreApi.Modules.Characters.Domain.Enums;
using CharacterCrucible.CoreApi.SharedKernel;

namespace CharacterCrucible.CoreApi.Modules.Characters.Domain.Exceptions;

/// <summary>The Characters module's rule refusals. Each factory pairs a code with its message.</summary>
public sealed class CharacterRuleException : DomainRuleException
{
    public const string CharacterInvalidStatusCode = "character.invalid-status";
    public const string AdvancementInvalidStatusCode = "advancement.invalid-status";
    public const string AdvancementTooManyInFlightCode = "advancement.too-many-in-flight";
    public const string AdvancementAlreadyRequestedCode = "advancement.already-requested";
    public const string AdvancementInsufficientXpCode = "advancement.insufficient-xp";

    private CharacterRuleException(string code, string message) : base(code, message)
    {
    }

    public static CharacterRuleException CannotApprove(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot approve a character that is not in the {CharacterStatus.PendingApproval} status. Current status: {current}.");

    public static CharacterRuleException CannotBanDraft(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot ban a character draft that is not in the {CharacterStatus.PendingApproval} status. Current status: {current}.");

    public static CharacterRuleException CannotGrantXp(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot grant XP to a character that is not in the {CharacterStatus.Active} status. Current status: {current}.");

    public static CharacterRuleException CannotRemoveFromPlay(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot remove a character from play that is not in the {CharacterStatus.Active} status. Current status: {current}.");

    public static CharacterRuleException CannotReturnToPlay(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot return a character to play that is not in the {CharacterStatus.Banned}, {CharacterStatus.Dead}, or {CharacterStatus.Retired} status. Current status: {current}.");

    public static CharacterRuleException CannotSendBack(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot send back a character that is not in the {CharacterStatus.PendingApproval} status. Current status: {current}.");

    public static CharacterRuleException CannotSubmitForApproval(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot submit a character for approval that is not in the {CharacterStatus.Draft} status. Current status: {current}.");

    public static CharacterRuleException CannotSubmitRequest(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot submit an advancement request for a character that is not in the {CharacterStatus.Active} status. Current status: {current}.");

    public static CharacterRuleException CannotUpdateDraft(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot update a character that is not in the {CharacterStatus.Draft} status. Current status: {current}.");

    public static CharacterRuleException CannotUnbanDraft(CharacterStatus current) =>
        new(CharacterInvalidStatusCode, $"Cannot unban a character that is not in the {CharacterStatus.DraftBanned} status. Current status: {current}.");

    public static CharacterRuleException TooManyInFlight(int limit) =>
        new(AdvancementTooManyInFlightCode, $"Not able to submit the request. The character already has {limit} requests pending.");

    public static CharacterRuleException AlreadyRequested(TargetKind kind, string key) =>
        new(AdvancementAlreadyRequestedCode, $"Cannot submit a request for {kind} '{key}' because it is already pending.");

    public static CharacterRuleException InsufficientXp(int available, int cost) =>
        new(AdvancementInsufficientXpCode, $"Cannot submit this request because the character has insufficient XP. Available: {available}, Required: {cost}.");

    public static CharacterRuleException CannotApproveRequest(RequestStatus current) =>
        new(AdvancementInvalidStatusCode, $"Cannot approve a request that is not in the {RequestStatus.PendingApproval} status. Current status: {current}.");

    public static CharacterRuleException CannotRejectRequest(RequestStatus current) =>
        new(AdvancementInvalidStatusCode, $"Cannot reject a request that is not in the {RequestStatus.PendingApproval} status. Current status: {current}.");
}
