using CharacterCrucible.CoreApi.Modules.Characters.Domain.Constants;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Enums;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.Exceptions;
using CharacterCrucible.CoreApi.Modules.Characters.Domain.ValueObjects;

using static CharacterCrucible.CoreApi.Modules.Characters.Domain.ValueObjects.AuditChanges;

namespace CharacterCrucible.CoreApi.Modules.Characters.Domain.Entities;

public partial class Character
{
    public void Approve(Actor actor, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status != CharacterStatus.PendingApproval)
        {
            throw CharacterRuleException.CannotApprove(Status);
        }

        var approvedAt = timeProvider.GetUtcNow();
        RecordAudit(actor, AuditAction.CharacterApproved, StatusChange(CharacterStatus.PendingApproval, CharacterStatus.Active), "Character approved", timeProvider);

        for (var i = 0; i < _abilities.Count; i++)
        {
            _abilities[i] = _abilities[i] with { AcquiredDate = approvedAt };
        }

        Status = CharacterStatus.Active;
    }

    public void SendBack(string reason)
    {
        if (Status != CharacterStatus.PendingApproval)
        {
            throw CharacterRuleException.CannotSendBack(Status);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Length, FieldLengths.Reason, nameof(reason));

        Status = CharacterStatus.Draft;
    }

    public void RemoveFromPlay(Actor actor, CharacterStatus status, string reason, TimeProvider timeProvider)
    {
        if (Status != CharacterStatus.Active)
        {
            throw CharacterRuleException.CannotRemoveFromPlay(Status);
        }

        if (status != CharacterStatus.Banned && status != CharacterStatus.Dead && status != CharacterStatus.Retired)
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, $"Invalid character status for removal from play. Must be {CharacterStatus.Banned}, {CharacterStatus.Dead}, or {CharacterStatus.Retired}.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Length, FieldLengths.Reason, nameof(reason));

        RecordAudit(actor, AuditAction.StatusChanged, StatusChange(CharacterStatus.Active, status), reason, timeProvider);
        Status = status;
    }

    public void ReturnToPlay(Actor actor, string reason, TimeProvider timeProvider)
    {
        if (Status != CharacterStatus.Banned && Status != CharacterStatus.Dead && Status != CharacterStatus.Retired)
        {
            throw CharacterRuleException.CannotReturnToPlay(Status);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Length, FieldLengths.Reason, nameof(reason));

        var previous = Status;
        RecordAudit(actor, AuditAction.StatusChanged, StatusChange(previous, CharacterStatus.Active), reason, timeProvider);
        Status = CharacterStatus.Active;
    }

    public void SubmitForApproval()
    {
        if (Status != CharacterStatus.Draft)
        {
            throw CharacterRuleException.CannotSubmitForApproval(Status);
        }

        Status = CharacterStatus.PendingApproval;
    }

    public void BanDraft(string reason)
    {
        if (Status != CharacterStatus.PendingApproval)
        {
            throw CharacterRuleException.CannotBanDraft(Status);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Length, FieldLengths.Reason, nameof(reason));

        Status = CharacterStatus.DraftBanned;
    }

    public void UnbanDraft(string reason)
    {
        if (Status != CharacterStatus.DraftBanned)
        {
            throw CharacterRuleException.CannotUnbanDraft(Status);
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reason.Length, FieldLengths.Reason, nameof(reason));

        Status = CharacterStatus.Draft;
    }
}
