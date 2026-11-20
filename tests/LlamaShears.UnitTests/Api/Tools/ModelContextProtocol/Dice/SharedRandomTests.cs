using LlamaShears.Api.Tools.ModelContextProtocol.Dice;

namespace LlamaShears.UnitTests.Api.Tools.ModelContextProtocol.Dice;

public sealed class SharedRandomTests
{
    [Test]
    public async Task NextStaysInsideTheRequestedRange()
    {
        var random = new SharedRandom();

        for (var i = 0; i < 32; i++)
        {
            var face = random.Next(1, 7);
            await Assert.That(face).IsGreaterThanOrEqualTo(1);
            await Assert.That(face).IsLessThan(7);
        }
    }
}
