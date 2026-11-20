using System.ComponentModel;
using ModelContextProtocol.Server;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

[McpServerToolType]
public sealed class DiceTools
{
    private readonly IDiceRoller _roller;

    public DiceTools(IDiceRoller roller)
    {
        _roller = roller;
    }

    [McpServerTool(Name = "dice_roll", Destructive = false, OpenWorld = false, ReadOnly = true)]
    [Description("Rolls dice and returns each face plus the total. notation is standard dice notation: one or more NdS groups and optional constants. Examples: 1d20, d6, 2d6+3, 2d6+1d4-1, -1d4. A leading number is the count (default 1). Sides are the number after d. + and - apply to the following die group or constant. times repeats the whole expression (default 1, maximum 20). Each group may have 1–100 dice with 2–1000 sides, and the notation must include at least one die. Returns rolled, notation, times, rolls (groups with count, sides, sign, faces, subtotal, plus modifier and total), total across repeats, and error.")]
    public DiceRollResult RollDice(
        [Description("Dice notation to roll, such as 2d6+3 or 1d20.")]
        string notation,
        [Description("How many times to roll the whole expression. Defaults to 1. Maximum 20.")]
        int times = 1,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _roller.Roll(notation, times);
    }
}
