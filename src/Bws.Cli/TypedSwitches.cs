using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// The switches of a line, read as they go past, with the value of each one that carries a value. The bare words
/// are <see cref="TypedWords"/>.
///
/// <b>Which switches exist is <see cref="OptionSurface.Surface"/>, and nothing here repeats it</b> except for the
/// ones that carry a value, which need one more fact. A switch added there is read here without another line - and
/// a switch read here that nothing on <see cref="CommandLine"/> asks about would be a word that does nothing, so
/// SwitchReadingTests walks all of them and asks what each one changed.
/// </summary>
internal sealed class TypedSwitches
{
    /// <summary>
    /// The switches that carry a value, after them or after an <c>=</c>, and whether an empty one says something.
    ///
    /// <b>Mostly it does not.</b> The query language turns back <c>!!!</c>, <c>name:""</c> and a field with nothing
    /// after it, because a script with a typo in its query must not receive the whole machine and a green exit
    /// code. <c>--query=</c> and <c>--query ""</c> are the same mistake one layer out, usually a shell that expanded
    /// a variable to nothing. An empty <c>--expect</c> would expect nothing and so pass everything, no search can be
    /// saved under an empty name, a period of nothing is not a period, neither is a time to look back to, and an
    /// empty account is not an account.
    /// <b>No --query means everything, and an EMPTY one means somebody typed something that came to nothing.</b>
    /// Spaces alone count as empty, for the reason the query language treats them so.
    ///
    /// <b>Four may be empty.</b> An empty note is a note, which is not the same as a snapshot with none. An empty
    /// program or message is how the recovery verb takes one away. And an empty <c>--timeout</c> goes on to the
    /// sentence about what is not a number of seconds, which says more than "the value is missing".
    /// </summary>
    private static readonly (string Option, bool MayBeEmpty)[] WithAValue =
    [
        ("--query", false),
        ("--saved", false),
        ("--expect", false),
        ("--since", false),
        ("--note", true),
        ("--timeout", true),
        ("--remove-logon-right", false),
        (RecoveryCommandWords.Reset, false),
        (RecoveryCommandWords.Program, true),
        (RecoveryCommandWords.Message, true),
        (RecoveryCommandWords.OnErrorStops, false)
    ];

    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private readonly List<string> _given = [];
    private readonly List<string> _incomplete = [];
    private readonly List<string> _rejected = [];

    /// <summary>See <see cref="CommandLine.Help"/>.</summary>
    internal bool Help { get; private set; }

    /// <summary>See <see cref="CommandLine.Version"/>.</summary>
    internal bool Version { get; private set; }

    /// <summary>See <see cref="CommandLine.Rejected"/>.</summary>
    internal IReadOnlyList<string> Rejected => _rejected;

    /// <summary>See <see cref="CommandLine.Incomplete"/>.</summary>
    internal IReadOnlyList<string> Incomplete => _incomplete;

    /// <summary>See <see cref="CommandLine.Repeated"/>. In the order typed, each named once.</summary>
    internal IReadOnlyList<string> Repeated =>
    [
        .. _given
            .Where(option => Array.Exists(WithAValue, one => one.Option == option))
            .GroupBy(option => option, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
    ];

    /// <summary>Whether a switch was given.</summary>
    internal bool Has(string option) => _given.Contains(option, StringComparer.Ordinal);

    /// <summary>The value a switch was given, as typed. Null when it was not given, or was given none.</summary>
    internal string? ValueOf(string option) => _values.GetValueOrDefault(option);

    /// <summary>See <see cref="CommandLine.Misplaced"/>. In the order typed, each named once.</summary>
    internal IReadOnlyList<string> NotFor(CommandKind kind) =>
    [
        .. _given
            .Distinct(StringComparer.Ordinal)
            .Where(option => !OptionSurface.Surface.Single(entry => entry.Option == option).Verbs.Contains(kind))
    ];

    /// <summary>
    /// Takes the argument at <paramref name="index"/>, and the one after it when that is its value.
    ///
    /// Help and version are asked about first and are not in the table of switches, because they are questions
    /// about the tool rather than options belonging to a verb. Putting them there would make "bws --help" require
    /// a verb, which is the opposite of what somebody typing it wants.
    /// </summary>
    internal void Take(string[] arguments, ref int index)
    {
        var argument = arguments[index];

        if (Arguments.Matches(argument, "--help") || Arguments.Matches(argument, "-h"))
        {
            Help = true;
        }
        else if (Arguments.Matches(argument, "--version"))
        {
            Version = true;
        }
        else if (!TakeOneWithAValue(arguments, ref index) && !TakeOneWithout(argument))
        {
            _rejected.Add(argument);
        }
    }

    /// <summary>Both spellings, <c>--query x</c> and <c>--query=x</c>, because both are what people's fingers do.</summary>
    private bool TakeOneWithAValue(string[] arguments, ref int index)
    {
        var argument = arguments[index];

        foreach (var (option, mayBeEmpty) in WithAValue)
        {
            string? value;

            if (argument.StartsWith(option + "=", StringComparison.OrdinalIgnoreCase))
            {
                value = argument[(option.Length + 1)..];
            }
            else if (Arguments.Matches(argument, option))
            {
                value = Arguments.NeedsValue(arguments, index) ? null : arguments[++index];
            }
            else
            {
                continue;
            }

            Keep(option, value, mayBeEmpty);

            return true;
        }

        return false;
    }

    /// <summary>
    /// A switch that needs a value and did not get one is a mistake, not an empty value. Treating it as empty would
    /// quietly list everything, or write a snapshot without the note somebody was in the middle of saying.
    /// </summary>
    private void Keep(string option, string? value, bool mayBeEmpty)
    {
        _given.Add(option);

        if (value is null || (!mayBeEmpty && string.IsNullOrWhiteSpace(value)))
        {
            _incomplete.Add(option);
        }
        else
        {
            _values[option] = value;
        }
    }

    private bool TakeOneWithout(string argument)
    {
        var option = Array.Find(OptionSurface.Surface, entry => Arguments.Matches(argument, entry.Option)).Option;

        if (option is null)
        {
            return false;
        }

        _given.Add(option);

        return true;
    }
}
