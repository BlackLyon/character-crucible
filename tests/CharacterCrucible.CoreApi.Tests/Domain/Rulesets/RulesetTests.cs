using CharacterCrucible.CoreApi.Modules.Rulesets.Domain.Entities;

namespace CharacterCrucible.CoreApi.Tests.Domain.Rulesets;

/// <summary>Guards on creating a ruleset.</summary>
public class RulesetTests
{
    // Each case blanks one argument, so the parameter the refusal names is the one under test.
    private static readonly Dictionary<string, Func<Ruleset>> BlankArguments = new()
    {
        { "name", () => new Ruleset("   ", "A test system.", "Test publisher") },
        { "description", () => new Ruleset("Test system", "   ", "Test publisher") },
        { "publisher", () => new Ruleset("Test system", "A test system.", "   ") },
    };

    public static TheoryData<string> EveryBlankArgument => new(BlankArguments.Keys);

    [Theory]
    [MemberData(nameof(EveryBlankArgument))]
    public void A_ruleset_cannot_be_created_with_a_blank_argument(string argument)
    {
        var refused = Assert.Throws<ArgumentException>(() => BlankArguments[argument]());

        Assert.Equal(argument, refused.ParamName);
    }
}
