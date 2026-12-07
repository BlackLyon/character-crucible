using CharacterCrucible.CoreApi.Modules.Characters.Domain.Constants;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Entities;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.ValueObjects;
using Microsoft.Extensions.Time.Testing;

namespace CharacterCrucible.CoreApi.Tests.Builders;

/// <summary>
/// Where test characters, drafts and requests start: <see cref="ACharacter"/>, <see cref="ADraft"/>,
/// <see cref="ATraitRequest"/> and <see cref="AnAbilityRequest"/>, plus the values they share.
/// </summary>
internal static class TestCharacters
{
    /// <summary>Non-zero minutes and seconds, so a truncated timestamp can't pass by accident.</summary>
    public static readonly DateTimeOffset Now = new(2026, 3, 1, 14, 37, 9, TimeSpan.Zero);

    public static readonly Actor Player = new(Guid.CreateVersion7(), ActorRole.Player);
    public static readonly Actor Narrator = new(Guid.CreateVersion7(), ActorRole.Narrator);
    public static readonly Actor Worker = new(Guid.CreateVersion7(), ActorRole.Worker);

    public const string EngineVersion = "rules-test-1";

    /// <summary>A fresh clock per call, so a test that advances time can't move another's.</summary>
    public static FakeTimeProvider Clock() => new(Now);

    /// <summary>A Draft character unless told otherwise; <c>.Build()</c> makes it.</summary>
    public static CharacterBuilder ACharacter() => new();

    /// <summary>A Queued request to raise strength to 3, free, unless told otherwise.</summary>
    public static AdvancementRequestBuilder ATraitRequest(Character character) => new(character, TargetKind.Trait);

    /// <summary>A Queued request for riposte, free, unless told otherwise.</summary>
    public static AdvancementRequestBuilder AnAbilityRequest(Character character) => new(character, TargetKind.Ability);

    /// <summary>Strength 2, swordsmanship 1 and no abilities unless told otherwise; <c>.Build()</c> makes it.</summary>
    public static DraftBuilder ADraft() => new();

    /// <summary>Every status except <paramref name="allowed"/>, for a theory that each one is refused. Character or request statuses.</summary>
    public static TheoryData<TStatus> StatusesExcept<TStatus>(params TStatus[] allowed) where TStatus : struct, Enum =>
        new(Enum.GetValues<TStatus>().Except(allowed));

    /// <summary>Reasons every reason check must refuse, keyed by a readable name for theory case names.</summary>
    public static readonly IReadOnlyDictionary<string, string> BadReasons = new Dictionary<string, string>
    {
        { "empty", "" },
        { "whitespace", "   " },
        { "over the limit", new string('x', FieldLengths.Reason + 1) },
    };

    /// <summary>Character statuses other than Draft, for the methods that only work on a draft.</summary>
    public static TheoryData<CharacterStatus> NotDraft => StatusesExcept(CharacterStatus.Draft);

    /// <summary>Request statuses a request can't be applied, marked applied or marked failed from.</summary>
    public static TheoryData<RequestStatus> NotAppliable => StatusesExcept(RequestStatus.Queued, RequestStatus.Approved);

    /// <summary>Request statuses that are no longer in flight.</summary>
    public static TheoryData<RequestStatus> Finished =>
        StatusesExcept(RequestStatus.Queued, RequestStatus.PendingApproval, RequestStatus.Approved);
}
