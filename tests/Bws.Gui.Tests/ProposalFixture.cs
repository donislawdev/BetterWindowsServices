using System.IO;
using Bws.Core;
using Bws.Core.Assistants;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// A window over three services, with a file that says how far an assistant may go. One of the three is an antivirus, so
/// that the same action is a plain plan over one service and a risky one over another.
/// </summary>
internal static class ProposalFixture
{
    /// <summary>
    /// The mutex these windows hold among themselves. The program's own belongs to the whole session of Windows: the
    /// tests of the command line, which run beside these in CI, and a window somebody works in would both see it.
    /// </summary>
    internal static readonly string Held = @"Local\Bws.Gui.Tests." + Guid.NewGuid();

    /// <param name="allowed">What the file of this account says.</param>
    /// <param name="elevated">Whether the window has administrator rights, as one started by "Restart as admin" has.</param>
    /// <param name="behindTheSpooler">A service that needs the print spooler to run.</param>
    internal static async Task<(MainWindow Window, MainViewModel Model)> Opened(
        AssistantReach allowed, bool elevated = true, string? behindTheSpooler = null)
    {
        // The styles a window is made of. Without this a class passes only after another one has loaded them.
        _ = WpfHost.Resources;

        var machine = new LiveMachine(
            Rows.Entry("Spooler", "Print Spooler"), Rows.Entry("W32Time", "Windows Time"), Rows.Entry("WinDefend", "Defender"));

        if (behindTheSpooler is not null)
        {
            _ = machine.DependedOnBy("Spooler", behindTheSpooler);
        }

        var model = new MainViewModel(machine, new SteppedClock())
        {
            Accounts = new LocalAccounts(),
            Planned = new Planned { Elevated = elevated }
        };

        await model.LoadAsync();

        var file = WpfHost.Nowhere();

        AssistantAccess.Write(Path.GetDirectoryName(file.Where)!, allowed);

        var window = WpfHost.Attached(WpfHost.On(() => new MainWindow(file, model)));

        WpfHost.On(() =>
        {
            // What the window comes with is the name bws looks for.
            Assert.Equal(AssistantProposal.Waiting, window.Proposals.HeldAs);
            window.Proposals.HeldAs = Held;
            window.Entries.ItemsSource = model.Rows;
            window.Entries.SelectedItem = model.Rows.First(row => row.ServiceName == "W32Time");
        });
        WpfHost.Settled();

        return (window, model);
    }

    /// <summary>Whether a window holds the mutex of a waiting plan, which is what <c>bws</c> looks for.</summary>
    internal static bool Waits()
    {
        if (!Mutex.TryOpenExisting(Held, out var held))
        {
            return false;
        }

        held.Dispose();

        return true;
    }
}

/// <summary>Knows every account as one of this computer, and lets all of them be asked about.</summary>
internal sealed class LocalAccounts : IAccountReader
{
    public Reading<AccountIdentity> Find(string name) =>
        Reading<AccountIdentity>.Present(new AccountIdentity("S-1-5-21-1-2-3-1001", AccountUse.User, Environment.MachineName, name[(name.LastIndexOf('\\') + 1)..]));

    public Reading<IReadOnlyList<string>> RightsOf(string sid) => Reading<IReadOnlyList<string>>.Present([]);

    public Reading<EntryLogon> ReadLogon(string serviceName) => Reading<EntryLogon>.Present(new EntryLogon("LocalSystem", Interactive: false));

    public Reading<IReadOnlyList<string>> SetToRunAs(string sid) => Reading<IReadOnlyList<string>>.Present([]);
}
