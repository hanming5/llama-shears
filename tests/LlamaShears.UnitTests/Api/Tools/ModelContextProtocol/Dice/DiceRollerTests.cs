using LlamaShears.Api.Tools.ModelContextProtocol.Dice;
using NSubstitute;

namespace LlamaShears.UnitTests.Api.Tools.ModelContextProtocol.Dice;

public sealed class DiceRollerTests
{
    [Test]
    public async Task RollReturnsScriptedFacesAndTotal()
    {
        var random = Substitute.For<IRandom>();
        random.Next(1, 7).Returns(3, 5);
        var roller = new DiceRoller(random);

        var result = roller.Roll("2d6");

        await Assert.That(result.Rolled).IsTrue();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Notation).IsEqualTo("2d6");
        await Assert.That(result.Times).IsEqualTo(1);
        await Assert.That(result.Total).IsEqualTo(8);
        await Assert.That(result.Rolls).HasSingleItem();
        var outcome = result.Rolls[0];
        await Assert.That(outcome.Modifier).IsEqualTo(0);
        await Assert.That(outcome.Total).IsEqualTo(8);
        await Assert.That(outcome.Groups).HasSingleItem();
        await Assert.That(outcome.Groups[0].Count).IsEqualTo(2);
        await Assert.That(outcome.Groups[0].Sides).IsEqualTo(6);
        await Assert.That(outcome.Groups[0].Sign).IsEqualTo(1);
        await Assert.That(outcome.Groups[0].Faces.ToArray()).IsEquivalentTo([3, 5]);
        await Assert.That(outcome.Groups[0].Subtotal).IsEqualTo(8);
        random.Received(2).Next(1, 7);
    }

    [Test]
    public async Task RollAppliesModifierAndSeparateDieGroups()
    {
        var random = Substitute.For<IRandom>();
        random.Next(1, 7).Returns(4, 2);
        random.Next(1, 5).Returns(3);
        var roller = new DiceRoller(random);

        var result = roller.Roll("2d6+1d4-1");

        await Assert.That(result.Rolled).IsTrue();
        await Assert.That(result.Total).IsEqualTo(8);
        var outcome = result.Rolls[0];
        await Assert.That(outcome.Modifier).IsEqualTo(-1);
        await Assert.That(outcome.Groups.Length).IsEqualTo(2);
        await Assert.That(outcome.Groups[0].Faces.ToArray()).IsEquivalentTo([4, 2]);
        await Assert.That(outcome.Groups[0].Subtotal).IsEqualTo(6);
        await Assert.That(outcome.Groups[1].Sides).IsEqualTo(4);
        await Assert.That(outcome.Groups[1].Faces.ToArray()).IsEquivalentTo([3]);
        await Assert.That(outcome.Groups[1].Subtotal).IsEqualTo(3);
    }

    [Test]
    public async Task NegativeGroupSubtractsTheRolledFaces()
    {
        var random = Substitute.For<IRandom>();
        random.Next(1, 5).Returns(4);
        var roller = new DiceRoller(random);

        var result = roller.Roll("-1d4");

        await Assert.That(result.Rolled).IsTrue();
        await Assert.That(result.Rolls[0].Groups[0].Sign).IsEqualTo(-1);
        await Assert.That(result.Rolls[0].Groups[0].Faces.ToArray()).IsEquivalentTo([4]);
        await Assert.That(result.Rolls[0].Groups[0].Subtotal).IsEqualTo(-4);
        await Assert.That(result.Total).IsEqualTo(-4);
    }

    [Test]
    public async Task ImplicitCountAndUppercaseDAreOneDie()
    {
        var random = Substitute.For<IRandom>();
        random.Next(1, 21).Returns(17);
        var roller = new DiceRoller(random);

        var result = roller.Roll("  D20  ");

        await Assert.That(result.Rolled).IsTrue();
        await Assert.That(result.Notation).IsEqualTo("D20");
        await Assert.That(result.Rolls[0].Groups[0].Count).IsEqualTo(1);
        await Assert.That(result.Rolls[0].Groups[0].Sides).IsEqualTo(20);
        await Assert.That(result.Total).IsEqualTo(17);
        random.Received(1).Next(1, 21);
    }

    [Test]
    public async Task TimesRollsTheExpressionAgainAndSumsTotals()
    {
        var random = Substitute.For<IRandom>();
        random.Next(1, 7).Returns(1, 6);
        var roller = new DiceRoller(random);

        var result = roller.Roll("1d6", times: 2);

        await Assert.That(result.Rolled).IsTrue();
        await Assert.That(result.Times).IsEqualTo(2);
        await Assert.That(result.Rolls.Length).IsEqualTo(2);
        await Assert.That(result.Rolls[0].Total).IsEqualTo(1);
        await Assert.That(result.Rolls[1].Total).IsEqualTo(6);
        await Assert.That(result.Total).IsEqualTo(7);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task RollRejectsBlankNotation(string? notation)
    {
        var result = new DiceRoller(Substitute.For<IRandom>()).Roll(notation!);

        await Assert.That(result.Rolled).IsFalse();
        await Assert.That(result.Error).IsEqualTo("Refused: notation is required.");
        await Assert.That(result.Rolls.IsEmpty).IsTrue();
    }

    [Test]
    public async Task RollRejectsAConstantWithNoDie()
    {
        var random = Substitute.For<IRandom>();
        var result = new DiceRoller(random).Roll("5");

        await Assert.That(result.Rolled).IsFalse();
        await Assert.That(result.Error).IsEqualTo("Refused: notation must include at least one die.");
        random.DidNotReceive().Next(Arg.Any<int>(), Arg.Any<int>());
    }

    [Test]
    [Arguments("2d1")]
    [Arguments("1d1001")]
    public async Task RollRejectsSidesOutsideTheAllowedRange(string notation)
    {
        var result = new DiceRoller(Substitute.For<IRandom>()).Roll(notation);

        await Assert.That(result.Rolled).IsFalse();
        await Assert.That(result.Error).IsEqualTo(
            $"Refused: a die must have between {DiceRoller.MinSides} and {DiceRoller.MaxSides} sides.");
    }

    [Test]
    [Arguments("0d6")]
    [Arguments("101d6")]
    public async Task RollRejectsDieCountOutsideTheAllowedRange(string notation)
    {
        var result = new DiceRoller(Substitute.For<IRandom>()).Roll(notation);

        await Assert.That(result.Rolled).IsFalse();
        await Assert.That(result.Error).IsEqualTo(
            $"Refused: a group may have between {DiceRoller.MinDicePerGroup} and {DiceRoller.MaxDicePerGroup} dice.");
    }

    [Test]
    [Arguments(0)]
    [Arguments(21)]
    public async Task RollRejectsTimesOutsideTheAllowedRange(int times)
    {
        var result = new DiceRoller(Substitute.For<IRandom>()).Roll("1d6", times);

        await Assert.That(result.Rolled).IsFalse();
        await Assert.That(result.Error).IsEqualTo(
            $"Refused: times must be between {DiceRoller.MinTimes} and {DiceRoller.MaxTimes}.");
    }

    [Test]
    [Arguments("2d6+")]
    [Arguments("2d")]
    [Arguments("2d6x")]
    public async Task RollRejectsIncompleteOrUnexpectedNotation(string notation)
    {
        var result = new DiceRoller(Substitute.For<IRandom>()).Roll(notation);

        await Assert.That(result.Rolled).IsFalse();
        await Assert.That(result.Error).IsNotNull();
    }

    [Test]
    public async Task RollRejectsANullRandom()
    {
        await Assert.That(() => new DiceRoller(null!)).Throws<ArgumentNullException>();
    }
}
