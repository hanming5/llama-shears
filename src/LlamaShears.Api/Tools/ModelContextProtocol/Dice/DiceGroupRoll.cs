using System.Collections.Immutable;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

public sealed record DiceGroupRoll(
    int Count,
    int Sides,
    int Sign,
    ImmutableArray<int> Faces,
    int Subtotal);
