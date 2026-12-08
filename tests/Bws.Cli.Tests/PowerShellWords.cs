namespace Bws.Cli.Tests;

/// <summary>
/// Words the way PowerShell hands them to a program, for the two quoted forms the core writes and
/// nothing else - a model of a measurement, not a shell.
///
/// <b>What it was measured against.</b> On pwsh 7.6.6, 2026-10-05 (stability report W-12): a word in
/// double quotes arrives whole, a word in single quotes arrives whole with each doubled quote mark
/// made one, and <c>--</c> reaches the program. On pwsh 7.6.7, 2026-10-16: a bare word that looks
/// like a number - <c>1kb</c>, <c>0x10</c>, <c>1e5</c>, <c>7n</c> - reaches a native program as
/// written, not as the number PowerShell would read it as.
///
/// <b>Windows PowerShell 5.1, one difference measured</b> (<see cref="WindowsPowerShell"/>): on Windows
/// Server 2025, 2026-12-08, <c>cmd /c echo [--program "" --message ""]</c> printed
/// <c>[--program  --message ]</c> - an empty word in quotes does not reach the program at all - while
/// <c>--program=""</c> reached it as <c>--program=</c>. Everything else about 5.1 NOT MEASURED, and the
/// model reads it the way it reads 7.
///
/// Its own file since 2026-10-16, when a second test began cutting lines with it: the guard that
/// checks a handful of names, and the property that checks any name.
///
/// <b>Outside quotes it accepts what the plan promises to write bare and nothing more</b> - letters,
/// digits, the dot, the underscore and the dash (EquivalentCommand.Typed). Anything else there is
/// syntax to PowerShell - a pipe, a semicolon, a dollar, a brace - and the model refuses the line
/// rather than reading it as part of a word, which is what it did until the review of #75: a
/// rendering that left a pipe bare would have passed.
/// </summary>
internal sealed class PowerShellWords
{
    private readonly List<string> _words = [];
    private readonly System.Text.StringBuilder _word = new();
    private readonly bool _dropsEmptyQuoted;
    private char? _quote;
    private bool _quoted;

    /// <summary>PowerShell 7, as measured above.</summary>
    internal PowerShellWords()
        : this(dropsEmptyQuoted: false)
    {
    }

    private PowerShellWords(bool dropsEmptyQuoted) => _dropsEmptyQuoted = dropsEmptyQuoted;

    /// <summary>
    /// Windows PowerShell 5.1: the same, except that a word made of nothing but quotes is gone before the program
    /// sees it. A new model for each line, like the constructor.
    /// </summary>
    internal static PowerShellWords WindowsPowerShell() => new(dropsEmptyQuoted: true);

    internal List<string> Of(string line)
    {
        for (var index = 0; index < line.Length; index++)
        {
            if (_quote is null)
            {
                Outside(line[index]);
            }
            else if (Closes(line, ref index))
            {
                _quote = null;
            }
            else
            {
                _word.Append(line[index]);
            }
        }

        End();
        return _words;
    }

    private void End()
    {
        if (!(_dropsEmptyQuoted && _quoted && _word.Length == 0))
        {
            _words.Add(_word.ToString());
        }

        _word.Clear();
        _quoted = false;
    }

    private void Outside(char character)
    {
        if (character == ' ')
        {
            End();
        }
        else if (character == '"' || SingleMark(character))
        {
            _quote = character;
            _quoted = true;
        }
        else if (Bare(character))
        {
            _word.Append(character);
        }
        else
        {
            throw new InvalidOperationException(
                $"U+{(int)character:X4} stands outside quotes, where PowerShell reads it as syntax rather than as part of a word.");
        }
    }

    /// <summary>
    /// What the plan writes outside quotes - EquivalentCommand.Typed and the words around a name. The colon and
    /// the equals sign since 2026-11-24, for the recovery line (<c>restart:2m</c>, <c>--program=-dash</c>):
    /// measured that day on pwsh 7.7.0, <c>bws recovery Spooler program:1m --program=-dash --message='-x $y'</c>
    /// reached the tool as those three words, the quoted half joined to its switch.
    /// </summary>
    internal static bool Bare(char character) =>
        char.IsLetterOrDigit(character) || character is '.' or '_' or '-' or ':' or '=';

    /// <summary>
    /// Whether the character at the index ends the quoted word. Inside single quotes a doubled mark
    /// is one character rather than an end - the index moves to the second of the pair, which is kept.
    /// </summary>
    private bool Closes(string line, ref int index)
    {
        if (_quote == '"' || !SingleMark(line[index]))
        {
            return _quote == '"' && line[index] == '"';
        }

        if (index + 1 < line.Length && SingleMark(line[index + 1]))
        {
            index++;
            return false;
        }

        return true;
    }

    private static bool SingleMark(char character) =>
        character is '\'' or (char)0x2018 or (char)0x2019 or (char)0x201A or (char)0x201B;
}
