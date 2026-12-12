using System.Collections.Immutable;
using System.Text;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Sqlite;

internal static class SqliteBatchSplitter
{
    // CREATE [TEMP] TRIGGER bodies hold their own ';'-terminated statements;
    // the trigger only ends at "END;". Same rule as SQLite's sqlite3_complete.
    private enum StatementState
    {
        Start,
        Create,
        Normal,
        Trigger,
        TriggerSemicolon,
        TriggerEnd,
    }

    public static ImmutableArray<string> Split(string sql)
    {
        var statements = new List<string>();
        var current = new StringBuilder();
        var state = StatementState.Start;
        var i = 0;
        while (i < sql.Length)
        {
            var c = sql[i];
            if (c == '-' && i + 1 < sql.Length && sql[i + 1] == '-')
            {
                AppendLineComment(sql, current, ref i);
                continue;
            }

            if (c == '/' && i + 1 < sql.Length && sql[i + 1] == '*')
            {
                AppendBlockComment(sql, current, ref i);
                continue;
            }

            if (c is '\'' or '"' or '`' or '[')
            {
                AppendQuoted(sql, current, ref i, c);
                state = AfterWord(state, string.Empty);
                continue;
            }

            if (c == ';')
            {
                if (state is StatementState.Trigger or StatementState.TriggerSemicolon)
                {
                    current.Append(c);
                    state = StatementState.TriggerSemicolon;
                }
                else
                {
                    Flush(statements, current);
                    state = StatementState.Start;
                }

                i++;
                continue;
            }

            if (IsWordCharacter(c))
            {
                var start = i;
                while (i < sql.Length && IsWordCharacter(sql[i]))
                {
                    i++;
                }

                current.Append(sql, start, i - start);
                state = AfterWord(state, sql[start..i]);
                continue;
            }

            if (!char.IsWhiteSpace(c))
            {
                state = AfterWord(state, string.Empty);
            }

            current.Append(c);
            i++;
        }

        Flush(statements, current);
        return [.. statements];
    }

    private static StatementState AfterWord(StatementState state, string word) => state switch
    {
        StatementState.Start when IsKeyword(word, "CREATE") => StatementState.Create,
        StatementState.Create when IsKeyword(word, "TEMP") || IsKeyword(word, "TEMPORARY") => StatementState.Create,
        StatementState.Create when IsKeyword(word, "TRIGGER") => StatementState.Trigger,
        StatementState.Start or StatementState.Create => StatementState.Normal,
        StatementState.TriggerSemicolon when IsKeyword(word, "END") => StatementState.TriggerEnd,
        StatementState.TriggerSemicolon or StatementState.TriggerEnd => StatementState.Trigger,
        _ => state,
    };

    private static bool IsKeyword(string word, string keyword) =>
        string.Equals(word, keyword, StringComparison.OrdinalIgnoreCase);

    private static bool IsWordCharacter(char c) =>
        char.IsAsciiLetterOrDigit(c) || c is '_' or '$' || c > '\x7f';

    private static void AppendLineComment(string sql, StringBuilder current, ref int i)
    {
        while (i < sql.Length)
        {
            var c = sql[i];
            current.Append(c);
            i++;
            if (c == '\n')
            {
                break;
            }
        }
    }

    private static void AppendBlockComment(string sql, StringBuilder current, ref int i)
    {
        current.Append(sql[i]);
        current.Append(sql[i + 1]);
        i += 2;
        while (i < sql.Length)
        {
            var c = sql[i];
            current.Append(c);
            i++;
            if (c == '*' && i < sql.Length && sql[i] == '/')
            {
                current.Append(sql[i]);
                i++;
                break;
            }
        }
    }

    private static void AppendQuoted(string sql, StringBuilder current, ref int i, char opener)
    {
        var closer = opener == '[' ? ']' : opener;
        current.Append(sql[i]);
        i++;
        while (i < sql.Length)
        {
            var c = sql[i];
            current.Append(c);
            i++;
            if (c != closer)
            {
                continue;
            }

            if (opener != '[' && i < sql.Length && sql[i] == closer)
            {
                current.Append(sql[i]);
                i++;
                continue;
            }

            break;
        }
    }

    private static void Flush(List<string> statements, StringBuilder current)
    {
        var statement = current.ToString().Trim();
        current.Clear();
        if (statement.Length > 0)
        {
            statements.Add(statement);
        }
    }
}
