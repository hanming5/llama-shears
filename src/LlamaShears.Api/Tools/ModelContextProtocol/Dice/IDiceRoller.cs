namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

/// <summary>
/// Rolls standard dice notation through an <see cref="IRandom"/> source.
/// </summary>
public interface IDiceRoller
{
    /// <summary>
    /// Rolls <paramref name="notation"/> <paramref name="times"/> times.
    /// A refused notation returns <see cref="DiceRollResult.Rolled"/> false and an <see cref="DiceRollResult.Error"/>.
    /// </summary>
    DiceRollResult Roll(string notation, int times = 1);
}
