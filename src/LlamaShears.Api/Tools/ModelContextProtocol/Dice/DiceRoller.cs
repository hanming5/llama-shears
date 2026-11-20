using System.Collections.Immutable;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

public sealed class DiceRoller : IDiceRoller
{
    public const int MinDicePerGroup = 1;
    public const int MaxDicePerGroup = 100;
    public const int MinSides = 2;
    public const int MaxSides = 1000;
    public const int MinTimes = 1;
    public const int MaxTimes = 20;
    public const int MaxNotationLength = 200;
    public const int MaxConstant = 1_000_000;

    private readonly IRandom _random;

    public DiceRoller(IRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _random = random;
    }

    public DiceRollResult Roll(string notation, int times = 1)
    {
        if (string.IsNullOrWhiteSpace(notation))
        {
            return Refuse("Refused: notation is required.");
        }

        if (notation.Length > MaxNotationLength)
        {
            return Refuse($"Refused: notation must be at most {MaxNotationLength} characters.");
        }

        if (times < MinTimes || times > MaxTimes)
        {
            return Refuse($"Refused: times must be between {MinTimes} and {MaxTimes}.");
        }

        if (!TryParse(notation, out var groups, out var modifier, out var error))
        {
            return Refuse(error);
        }

        var rolls = new DiceRollOutcome[times];
        var total = 0;
        for (var i = 0; i < times; i++)
        {
            rolls[i] = RollOnce(groups, modifier);
            total += rolls[i].Total;
        }

        return new DiceRollResult(
            Rolled: true,
            Notation: notation.Trim(),
            Times: times,
            Rolls: [.. rolls],
            Total: total);
    }

    private DiceRollOutcome RollOnce(ImmutableArray<ParsedDie> groups, int modifier)
    {
        var rolled = new DiceGroupRoll[groups.Length];
        var total = modifier;
        for (var groupIndex = 0; groupIndex < groups.Length; groupIndex++)
        {
            var group = groups[groupIndex];
            var faces = new int[group.Count];
            var sum = 0;
            for (var faceIndex = 0; faceIndex < group.Count; faceIndex++)
            {
                var face = _random.Next(1, group.Sides + 1);
                faces[faceIndex] = face;
                sum += face;
            }

            var subtotal = group.Sign * sum;
            total += subtotal;
            rolled[groupIndex] = new DiceGroupRoll(group.Count, group.Sides, group.Sign, [.. faces], subtotal);
        }

        return new DiceRollOutcome([.. rolled], modifier, total);
    }

    private static bool TryParse(
        string notation,
        out ImmutableArray<ParsedDie> groups,
        out int modifier,
        out string error)
    {
        groups = [];
        modifier = 0;
        error = "";
        var text = notation.AsSpan();
        var index = 0;
        List<ParsedDie> parsed = [];
        var sawDie = false;

        SkipWhiteSpace(text, ref index);
        if (index >= text.Length)
        {
            error = "Refused: notation is required.";
            return false;
        }

        var sign = 1;
        if (text[index] is '+' or '-')
        {
            sign = text[index] == '-' ? -1 : 1;
            index++;
            SkipWhiteSpace(text, ref index);
            if (index >= text.Length)
            {
                error = "Refused: notation is incomplete.";
                return false;
            }
        }

        while (index < text.Length)
        {
            int count;
            var hasCount = false;
            if (char.IsAsciiDigit(text[index]))
            {
                if (!TryReadInt(text, ref index, out count))
                {
                    error = "Refused: a number in the notation does not fit in an integer.";
                    return false;
                }

                hasCount = true;
                SkipWhiteSpace(text, ref index);
            }
            else
            {
                count = 1;
            }

            if (index < text.Length && text[index] is 'd' or 'D')
            {
                index++;
                SkipWhiteSpace(text, ref index);
                if (index >= text.Length || !char.IsAsciiDigit(text[index]))
                {
                    error = "Refused: a die is missing its number of sides.";
                    return false;
                }

                if (!TryReadInt(text, ref index, out var sides))
                {
                    error = "Refused: a number in the notation does not fit in an integer.";
                    return false;
                }

                if (count < MinDicePerGroup || count > MaxDicePerGroup)
                {
                    error = $"Refused: a group may have between {MinDicePerGroup} and {MaxDicePerGroup} dice.";
                    return false;
                }

                if (sides < MinSides || sides > MaxSides)
                {
                    error = $"Refused: a die must have between {MinSides} and {MaxSides} sides.";
                    return false;
                }

                parsed.Add(new ParsedDie(count, sides, sign));
                sawDie = true;
            }
            else if (hasCount)
            {
                if (count > MaxConstant)
                {
                    error = $"Refused: a constant must be between -{MaxConstant} and {MaxConstant}.";
                    return false;
                }

                var next = (long)modifier + (long)sign * count;
                if (next is > int.MaxValue or < int.MinValue)
                {
                    error = $"Refused: a constant must be between -{MaxConstant} and {MaxConstant}.";
                    return false;
                }

                modifier = (int)next;
            }
            else
            {
                error = $"Refused: unexpected '{text[index]}' in notation.";
                return false;
            }

            SkipWhiteSpace(text, ref index);
            if (index >= text.Length)
            {
                break;
            }

            if (text[index] is not ('+' or '-'))
            {
                error = $"Refused: unexpected '{text[index]}' in notation.";
                return false;
            }

            sign = text[index] == '-' ? -1 : 1;
            index++;
            SkipWhiteSpace(text, ref index);
            if (index >= text.Length)
            {
                error = "Refused: notation is incomplete.";
                return false;
            }
        }

        if (!sawDie)
        {
            error = "Refused: notation must include at least one die.";
            return false;
        }

        groups = [.. parsed];
        return true;
    }

    private static bool TryReadInt(ReadOnlySpan<char> text, ref int index, out int value)
    {
        var start = index;
        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        return int.TryParse(text[start..index], out value);
    }

    private static void SkipWhiteSpace(ReadOnlySpan<char> text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }
    }

    private static DiceRollResult Refuse(string error) =>
        new(Rolled: false, Notation: null, Times: 0, Rolls: [], Total: 0, Error: error);

    private readonly record struct ParsedDie(int Count, int Sides, int Sign);
}
