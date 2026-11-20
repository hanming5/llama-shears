using System.Collections.Immutable;
using LlamaShears.Core.Tools.ModelContextProtocol;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

public sealed record DiceRollResult(
    bool Rolled,
    string? Notation,
    int Times,
    ImmutableArray<DiceRollOutcome> Rolls,
    int Total,
    string? Error = null) : IToolResponse;
