using System.Globalization;
using Bws.Core;
using Bws.Gui.ViewModels;
using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>
/// The window used in any order while the machine changes under it - services stopping, being renamed, removed and
/// installed between two readings, a reading that fails, a query typed wrong, the list held still under the
/// pointer, a panel left open on an entry. Every other test here is one sequence somebody thought of. This one
/// looks for the sequence nobody did (step 5 of the fuzzing project, backlog 599, in its small version).
///
/// <b>Beside it stands a machine kept in the simplest way</b>: what the window last read, the last query that
/// could be read, and which entries those two leave. After every step the list has to be exactly that. The rules
/// are written a second time rather than asked of the product, so a list that forgot to narrow and a list that
/// narrowed by the wrong thing are both seen.
///
/// <b>It found two on the day it was written, 2026-12-23.</b> The panel opened on a service that had gone while the
/// list was held still said nothing about it. And a service removed and installed again got a new row, so a list
/// held still went on showing the old one, which no reading reached any more.
///
/// <b>One thread and few draws</b>, because each draw is up to twenty readings.
/// </summary>
public sealed class WindowActionsPropertyTests
{
    [Fact]
    [Trait("search", "weekly")]
    public void Whatever_somebody_does_the_list_is_what_the_last_reading_and_the_last_query_leave()
    {
        // ON A WINDOW'S OWN THREAD, because every reading comes back through the context it started on, and what
        // keeps a tick and the panel's own reading from meeting inside one row is that a window has one. On the
        // pool's threads they did meet, once in 220,000 sequences - a fault of the test and not of the window.
        Steps.Searched(
            steps => WpfHost.On(() => Used(steps)).GetAwaiter().GetResult(),
            new(300) { Threads = 1, Print = steps => string.Join(", ", steps) });
    }

    private static async Task<bool> Used(List<Step> steps)
    {
        var desk = new Desk();

        await desk.Model.LoadAsync();

        foreach (var step in steps.Prepend(new Step(Does.Nothing, 0)))
        {
            await desk.Take(step);

            if (desk.Wrong() is { } wrong)
            {
                throw new InvalidOperationException($"After {step}: {wrong}");
            }
        }

        return true;
    }

    private enum Does
    {
        Nothing,
        Ask,
        MoveScope,
        Tick,
        ReadAgain,
        StopOne,
        StartOne,
        RenameOne,
        RemoveOne,
        InstallOne,
        FailTheNext,
        OpenOne,
        CloseThePanel,
        HoldTheList,
        LetGo
    }

    private readonly record struct Step(Does What, int Which)
    {
        public override string ToString() => $"{What} {Which}";
    }

    /// <summary>Reading weighted up, or most sequences would change the machine and never look.</summary>
    private static readonly Gen<List<Step>> Steps = Gen.Select(
        Gen.Frequency((3, Gen.Const(Does.Tick)), (1, Gen.Const(Does.ReadAgain)), (10, Gen.OneOf(Enum.GetValues<Does>()))),
        Gen.Int[0, 11]).Select(drawn => new Step(drawn.Item1, drawn.Item2)).List[1, 20];

    /// <summary>One entry as the plain machine holds it.</summary>
    private sealed record Held(string Name, bool Driver, bool Running, string Shown);

    /// <summary>A question, whether it can be read, and which entries it is about.</summary>
    private sealed record Question(string Typed, Func<Held, bool>? Takes);

    private static readonly Question[] Questions =
    [
        new(string.Empty, _ => true),
        new("status:running", one => one.Running),
        new("status:stopped", one => !one.Running),
        new("!status:running", one => !one.Running),
        new("spool", one => one.Name == "Spooler"),
        new("fresh", one => one.Shown.StartsWith("Fresh", StringComparison.Ordinal)),
        new("type:driver", one => one.Driver),
        new("status:running !type:driver", one => one.Running && !one.Driver),
        new("status:runing", null),
        new("statsu:running", null)
    ];

    private static readonly EntryScope[] Scopes = [EntryScope.Services, EntryScope.Drivers, EntryScope.Everything];

    /// <summary>The window's model over a machine that moves, and the plain machine beside it.</summary>
    private sealed class Desk
    {
        private static readonly Held[] AtFirst =
        [
            new("Spooler", false, true, "Print Spooler"), new("BITS", false, false, "Background transfer"), new("W32Time", false, true, "Time"),
            new("Winmgmt", false, true, "Instrumentation"), new("Ntfs", true, true, "File system"), new("Beep", true, false, "Beep")
        ];

        private readonly LiveMachine _machine = new([.. AtFirst.Select(Entry)]);
        private readonly Dictionary<string, Held> _real = AtFirst.ToDictionary(one => one.Name);

        private Dictionary<string, Held> _read = AtFirst.ToDictionary(one => one.Name);
        private Question _asked = Questions[0];
        private bool _mistaken;
        private bool _failed;
        private bool _failNext;
        private string? _open;
        private List<string>? _heldRows;

        internal Desk() => Model = new MainViewModel(_machine, new SteppedClock());

        internal MainViewModel Model { get; }

        internal Task Take(Step step)
        {
            if (step.What is Does.Tick or Does.ReadAgain)
            {
                return Look(whole: step.What == Does.ReadAgain);
            }

            AtOnce(step);

            return Task.CompletedTask;
        }

        /// <summary>Everything that needs no reading: what somebody does to the window, and what happens to the machine.</summary>
        private void AtOnce(Step step)
        {
            switch (step.What)
            {
                case Does.Ask:
                    Ask(Questions[step.Which % Questions.Length]);
                    break;
                case Does.MoveScope:
                    Model.Scope = Scopes[step.Which % Scopes.Length];
                    break;
                case Does.FailTheNext:
                    _machine.FailNext = new InvalidOperationException("no manager here");
                    _failNext = true;
                    break;
                case Does.OpenOne or Does.CloseThePanel:
                    ShowOrHide(step.What == Does.OpenOne, step.Which);
                    break;
                case Does.HoldTheList or Does.LetGo:
                    Hold(step.What == Does.HoldTheList);
                    break;
                default:
                    Change(step.What, AtFirst[step.Which % AtFirst.Length].Name);
                    break;
            }
        }

        /// <summary>What the window says that the plain machine does not, or nothing.</summary>
        internal string? Wrong() => Listed() ?? Moved() ?? Told() ?? Counts() ?? Panel();

        /// <summary>
        /// The rows are the ones the last reading and the last query leave, each once - or the held ones,
        /// untouched. An empty list has nothing under the pointer, so it takes rows even while it is held, and
        /// those are asked for by the same rule. Only their order is taken from the window.
        /// </summary>
        private string? Listed()
        {
            var rows = Names();
            var held = _heldRows is { Count: > 0 };

            var owed = held ? _heldRows! : [.. _read.Values.Where(one => InScope(one) && _asked.Takes!(one)).Select(one => one.Name)];
            var right = held
                ? owed.SequenceEqual(rows)
                : owed.Order(StringComparer.Ordinal).SequenceEqual(rows.Order(StringComparer.Ordinal));

            if (_heldRows is { Count: 0 })
            {
                _heldRows = rows;
            }

            return right ? null : $"the list holds [{string.Join(", ", rows)}] and should hold [{string.Join(", ", owed)}]";
        }

        private string? Moved() =>
            Model.Rows.FirstOrDefault(row => _read.TryGetValue(row.ServiceName, out var one) && !Same(row, one)) is { } stale
                ? $"{stale.ServiceName} reads {stale.Entry.Status} and '{stale.DisplayName}'"
                : null;

        private string? Told() =>
            Model.Says.QueryProblem.Length > 0 != _mistaken ? $"the query's problem reads '{Model.Says.QueryProblem}'"
            : Model.Says.Incomplete != _failed ? $"the line under the list reads '{Model.Says.Status}'"
            : null;

        private string? Counts()
        {
            var drivers = _read.Values.Count(one => one.Driver);
            int[] owed = [_read.Count - drivers, drivers, _read.Count];

            return Model.ScopePositions.Select(position => position.Count).SequenceEqual(owed)
                ? null
                : $"the tabs count {string.Join(", ", Model.ScopePositions.Select(position => position.Count.ToString(CultureInfo.InvariantCulture)))}";
        }

        private string? Panel() =>
            _open is null ? Model.Chosen.Showing ? "a panel is open" : null
            : !Model.Chosen.Showing ? "the panel closed by itself"
            : Model.Chosen.ShownName != _open ? $"the panel shows {Model.Chosen.ShownName} rather than {_open}"
            : Model.Chosen.Gone == _read.ContainsKey(_open) ? $"the panel says gone: {Model.Chosen.Gone} about {_open}"
            : null;

        private void Hold(bool held)
        {
            _heldRows = held ? _heldRows ?? Names() : null;
            Model.Interacting = held;
        }

        private void Ask(Question question)
        {
            Model.QueryText = question.Typed;
            _mistaken = question.Takes is null;

            // One that cannot be read leaves the last one that could answering.
            _asked = _mistaken ? _asked : question;
        }

        private void ShowOrHide(bool show, int which)
        {
            if (!show)
            {
                Model.Chosen.Hide();
                _open = null;
            }
            else if (Model.Rows.Count > 0)
            {
                Model.Chosen.Row = Model.Rows[which % Model.Rows.Count];
                Model.Chosen.Show();
                _open = Model.Chosen.Row.ServiceName;
            }
        }

        private void Change(Does what, string name)
        {
            if (what == Does.InstallOne && !_real.ContainsKey(name))
            {
                _real[name] = AtFirst.First(one => one.Name == name);
                _machine.Install(Entry(_real[name]));
            }

            if (!_real.TryGetValue(name, out var one))
            {
                return;
            }

            switch (what)
            {
                case Does.StopOne:
                    _machine.Stop(name);
                    _real[name] = one with { Running = false };
                    break;
                case Does.StartOne:
                    _machine.Start(name, 77);
                    _real[name] = one with { Running = true };
                    break;
                case Does.RenameOne:
                    _machine.Rename(name, "Fresh " + name);
                    _real[name] = one with { Shown = "Fresh " + name };
                    break;
                case Does.RemoveOne:
                    _machine.Remove(name);
                    _real.Remove(name);
                    break;
                default:
                    break;
            }
        }

        private async Task Look(bool whole)
        {
            await (whole ? Model.LoadAsync() : Model.RefreshAsync());

            _failed = _failNext;
            _failNext = false;

            if (_failed)
            {
                return;
            }

            // A tick asks only for states, so a name that changed waits for the next whole reading - and a
            // machine with other entries on it gets one at once.
            _read = whole || !_read.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(_real.Keys)
                ? new Dictionary<string, Held>(_real)
                : _read.ToDictionary(one => one.Key, one => one.Value with { Running = _real[one.Key].Running });
        }

        private bool InScope(Held one) => Model.Scope switch
        {
            EntryScope.Services => !one.Driver,
            EntryScope.Drivers => one.Driver,
            _ => true
        };

        private List<string> Names() => [.. Model.Rows.Select(row => row.ServiceName)];

        private static bool Same(EntryRow row, Held one) =>
            row.Entry.Status == EntryStatus.Running == one.Running && row.DisplayName == one.Shown;

        private static ScmEntry Entry(Held one) => (one.Driver ? Rows.Driver(one.Name) : Rows.Entry(one.Name)) with
        {
            DisplayName = one.Shown,
            Status = one.Running ? EntryStatus.Running : EntryStatus.Stopped,
            ProcessId = one.Running ? Reading<int>.Present(4) : Reading<int>.Absent()
        };
    }
}
