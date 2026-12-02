namespace CharacterCrucible.CoreApi.SharedKernel;

/// <summary>A refusal a correct client can trigger, with a stable code and a message safe to show the user.</summary>
public abstract class DomainRuleException : Exception
{
    protected DomainRuleException(string code, string message) : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
