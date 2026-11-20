using System.Collections.Immutable;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

public sealed record DiceRollOutcome(
    ImmutableArray<DiceGroupRoll> Groups,
    int Modifier,
    int Total);
