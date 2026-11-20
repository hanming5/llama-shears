namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

public sealed class SharedRandom : IRandom
{
    public int Next(int minInclusive, int maxExclusive) =>
        Random.Shared.Next(minInclusive, maxExclusive);
}
