using Bws.Core.Planning;
using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The check of one list, as the view in the middle of the window shows it: which entries, what they should be like,
/// and the last answer. Knows no reading and no window - <see cref="Checking"/> reads, and hands the answer here.
/// </summary>
public sealed class CheckForm : Checked
{
    private readonly CheckedList _list;
    private QueryAsTyped _typed;
    private CheckExpectation _finished;
    private bool _busy;
    private CheckAnswer? _answer;

    /// <param name="list">What the list shows.</param>
    /// <param name="expected">What the box starts with: what was in it when a check was last on screen.</param>
    internal CheckForm(CheckedList list, string expected)
    {
        ArgumentNullException.ThrowIfNull(list);

        _list = list;
        _typed = QueryAsTyped.Of(expected);
        _finished = CheckExpectation.Read(expected);

        Ready =
        [
            Answered("gui.filter.running", "status", "running"),
            Answered("gui.filter.stopped", "status", "stopped"),
            Answered("gui.filter.automatic", "start", "automatic"),
            Answered("gui.filter.disabled", "start", "disabled"),
            Answered("gui.filter.signedYes", "signed", "yes"),

            // What "running" most often means: an entry set to start by itself that is not running, and has no reason
            // of its own to be down. On the owner's machine 10 of 83 automatic services are stopped and 7 of them may be.
            Answered("gui.check.ready.shouldRun", "mismatch", "stopped", negated: true)
        ];
    }

    /// <summary>Which entries are checked, in words.</summary>
    public string Which => _list.Words;

    /// <summary>Why they cannot be checked: the search on the list has a mistake in it. Nothing when they can.</summary>
    public string WhichProblem =>
        _list.Parsed.IsValid ? string.Empty : Texts.Of("gui.check.which.mistaken", Told(_list.Parsed.Problems));

    /// <summary>What every one of them should be like, in the language of the search box.</summary>
    public string Expected
    {
        get => _typed.Text;
        set
        {
            var text = value ?? string.Empty;

            if (string.Equals(text, _typed.Text, StringComparison.Ordinal))
            {
                return;
            }

            _typed = QueryAsTyped.Of(text);
            _finished = CheckExpectation.Read(text);

            // The answer on screen was about the text before this one. Left there, it would say yes to a question
            // nobody asked.
            Answer = null;

            Raise(nameof(Expected));
            RaiseErrors(nameof(Expected));
            Raise(nameof(ExpectedProblem));
            Moved();

            foreach (var ready in Ready)
            {
                ready.Rethink();
            }
        }
    }

    /// <summary>
    /// What is wrong with it, while it is typed. Read the forgiving way the search box reads, so <c>status:</c> on the
    /// way to <c>status:running</c> does not turn the box red - <see cref="Withheld"/> has the rest.
    /// </summary>
    public string ExpectedProblem => _typed.Parsed.IsValid ? string.Empty : Told(_typed.Parsed.Problems);

    /// <summary>The common answers, one press each - the search box's own chips, writing into this box.</summary>
    public IReadOnlyList<FilterChip> Ready { get; }

    /// <summary>Whether the check can be made now.</summary>
    public bool CanCheck => !_busy && _list.Parsed.IsValid && _finished.Fault is null;

    /// <summary>Why the button is off, when nothing in red says so already - or that the machine is being read.</summary>
    public string Withheld => this switch
    {
        { _busy: true } => Texts.Of("gui.check.checking"),
        { WhichProblem.Length: > 0 } or { ExpectedProblem.Length: > 0 } => string.Empty,
        { _finished.Fault: ExpectationFault.Empty } => Texts.Of("gui.check.withheld.empty"),
        { _finished.Fault: ExpectationFault.WordsWithoutAField } => Texts.Of("gui.check.withheld.noField", string.Join(", ", _finished.WordsWithoutAField)),
        { _finished.Fault: ExpectationFault.Mistaken } => Told(_finished.Problems),
        _ => string.Empty
    };

    /// <summary>
    /// The last answer, or nothing until there is one. It stays while the machine is read again, so nothing jumps
    /// under a person who pressed F5.
    /// </summary>
    public CheckAnswer? Answer
    {
        get => _answer;
        private set => Set(ref _answer, value);
    }

    /// <inheritdoc />
    public override bool HasErrors => ExpectedProblem.Length > 0;

    /// <summary>What to read and judge, or nothing while the check cannot be made.</summary>
    internal CheckAsked? Asked => CanCheck
        ? new CheckAsked(Expected, _list.Parsed.Query!, _finished.Query!, EquivalentCommand.Check(_list.Query, Expected.Trim()))
        : null;

    /// <summary>Whether the machine is being read for this check right now.</summary>
    internal void Reading(bool busy)
    {
        if (_busy != busy)
        {
            _busy = busy;
            Moved();
        }
    }

    /// <summary>
    /// The answer to what was asked, and whether it is shown. It is not when the box says something else by now, because
    /// it would answer a question nobody can read on the screen. A text written over and put back is the same question,
    /// and this is its answer.
    /// </summary>
    internal bool Take(CheckAsked asked, CheckAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(asked);

        if (!string.Equals(asked.Text, Expected, StringComparison.Ordinal))
        {
            return false;
        }

        Answer = answer;

        return true;
    }

    /// <inheritdoc />
    protected override IEnumerable<string> ErrorsOf(string property) =>
        property == nameof(Expected) && HasErrors ? [ExpectedProblem] : [];

    private void Moved()
    {
        Raise(nameof(CanCheck));
        Raise(nameof(Withheld));
    }

    private FilterChip Answered(string label, string field, string value, bool negated = false) =>
        new(label, field, value, negated, () => _typed, text => Expected = text);

    /// <summary>Every mistake, not the first one - the search box's rule, and its words.</summary>
    private static string Told(IReadOnlyList<QueryProblem> problems) => string.Join(" ", problems.Select(QueryMessages.Of));
}

/// <summary>One press of "Check": the text it was asked with, the two queries, and the line for a script.</summary>
internal sealed record CheckAsked(string Text, Query Selection, Query Expected, CheckLine Command);
