using LlamaShears.Api.Tools.ModelContextProtocol.Dice;
using NSubstitute;

namespace LlamaShears.UnitTests.Api.Tools.ModelContextProtocol.Dice;

public sealed class DiceToolsTests
{
    [Test]
    public async Task RollDiceForwardsNotationAndTimes()
    {
        var expected = new DiceRollResult(
            Rolled: true,
            Notation: "1d20",
            Times: 2,
            Rolls: [],
            Total: 11);
        var roller = Substitute.For<IDiceRoller>();
        roller.Roll("1d20", 2).Returns(expected);
        var tools = new DiceTools(roller);

        var result = tools.RollDice("1d20", 2);

        await Assert.That(result).IsEqualTo(expected);
        roller.Received(1).Roll("1d20", 2);
    }

    [Test]
    public async Task CancelledCallDoesNotRoll()
    {
        var roller = Substitute.For<IDiceRoller>();
        var tools = new DiceTools(roller);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.That(() => tools.RollDice("1d6", cancellationToken: cancellation.Token))
            .Throws<OperationCanceledException>();
        roller.DidNotReceive().Roll(Arg.Any<string>(), Arg.Any<int>());
    }
}
