namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

/// <summary>
/// Source of random integers. Production code uses <see cref="SharedRandom"/>;
/// tests substitute an implementation that returns scripted values.
/// </summary>
public interface IRandom
{
    /// <summary>
    /// Returns an integer greater than or equal to <paramref name="minInclusive"/>
    /// and less than <paramref name="maxExclusive"/>.
    /// </summary>
    int Next(int minInclusive, int maxExclusive);
}
