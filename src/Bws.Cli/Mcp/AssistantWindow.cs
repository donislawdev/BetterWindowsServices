using System.ComponentModel;
using System.Diagnostics;
using Bws.Core.Assistants;

namespace Bws.Cli.Mcp;

/// <summary>What became of a proposal on its way to the person.</summary>
internal enum WindowOutcome
{
    /// <summary>The plan is on the screen.</summary>
    Shown,

    /// <summary>The window was started and has not said yet that the plan is on the screen.</summary>
    NotSaid,

    /// <summary>Another proposed plan is open and waits for the person.</summary>
    AnotherWaits,

    /// <summary>The last window was opened a moment ago.</summary>
    TooSoon,

    /// <summary>The proposal is too long to hand over.</summary>
    TooLong,

    /// <summary>The window is not beside this program.</summary>
    NoWindow,

    /// <summary>There is nobody at a screen here, as in a session over SSH.</summary>
    NoScreen,

    /// <summary>Windows did not start it.</summary>
    NotStarted
}

/// <summary>What became of it, and in Windows' words why, where Windows said.</summary>
internal sealed record WindowAnswer(WindowOutcome Outcome, string? Detail = null);

/// <summary>The way a plan gets in front of the person.</summary>
internal interface IAssistantWindow
{
    /// <summary>Whether a proposed plan is open and waits for the person.</summary>
    bool Waits { get; }

    /// <summary>Opens the window with a proposal and waits until the plan is on the screen.</summary>
    WindowAnswer Show(AssistantProposal proposal, CancellationToken cancelled);
}

/// <summary>
/// Starts the window of this program with a proposal. The only place where <c>bws</c> starts anything.
///
/// <para>
/// <b>Only the window that lies beside this program, and nothing else by any name</b> - no search along the path, no
/// name from a setting or from the assistant. Both programs are installed into one folder.
/// </para>
/// <para>
/// <b>Without administrator rights and without asking for them.</b> The person sees the plan first and asks for the
/// rights in the window. Asked for from here, a question of Windows would come up with no plan behind it, and one after
/// another until somebody says yes to be left alone.
/// </para>
/// </summary>
/// <param name="waiting">
/// The mutex of a waiting plan: <see cref="AssistantProposal.Waiting"/>. A test hands in a name of its own, because
/// that one belongs to the whole session of Windows and other tests and the program itself hold it meanwhile.
/// </param>
internal sealed class AssistantWindow(string waiting) : IAssistantWindow
{
    private const string Program = "BetterWindowsServices.exe";

    /// <summary>How long the window gets to show the plan. It reads every service first, which takes a slow computer some seconds.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The shortest time between two windows, and after a plan was last seen waiting, so that closing one is not
    /// answered by the next from an assistant that keeps asking.
    /// </summary>
    private static readonly TimeSpan Apart = TimeSpan.FromSeconds(10);

    private readonly Lock _gate = new();
    private long? _last;

    public bool Waits
    {
        get
        {
            try
            {
                if (!Mutex.TryOpenExisting(waiting, out var held))
                {
                    return false;
                }

                held.Dispose();

                return true;
            }
            catch (UnauthorizedAccessException)
            {
                // Held by a window with administrator rights, which this process may not even look at.
                return true;
            }
        }
    }

    public WindowAnswer Show(AssistantProposal proposal, CancellationToken cancelled)
    {
        // Two calls may arrive together, and the second one must not slip in before the first window holds the mutex.
        if (!_gate.TryEnter())
        {
            return new WindowAnswer(WindowOutcome.AnotherWaits);
        }

        try
        {
            if (Waits)
            {
                _last = Stopwatch.GetTimestamp();

                return new WindowAnswer(WindowOutcome.AnotherWaits);
            }

            return _last is { } last && Stopwatch.GetElapsedTime(last) < Apart ? new WindowAnswer(WindowOutcome.TooSoon)
                : proposal.Encode() is { } carried ? Opened(proposal, carried, cancelled)
                : new WindowAnswer(WindowOutcome.TooLong);
        }
        finally
        {
            _gate.Exit();
        }
    }

    private WindowAnswer Opened(AssistantProposal proposal, string carried, CancellationToken cancelled)
    {
        var program = Path.Combine(AppContext.BaseDirectory, Program);

        if (!Environment.UserInteractive)
        {
            return new WindowAnswer(WindowOutcome.NoScreen);
        }

        if (!File.Exists(program))
        {
            return new WindowAnswer(WindowOutcome.NoWindow);
        }

        using var onScreen = new EventWaitHandle(false, EventResetMode.ManualReset, proposal.OnScreen);

        // Through the shell, so that the window inherits none of the handles this process talks to the app with: it
        // stays open after the app is gone, and would keep the connection open with it.
        var start = new ProcessStartInfo(program) { UseShellExecute = true, WorkingDirectory = AppContext.BaseDirectory };
        start.ArgumentList.Add(AssistantProposal.Argument);
        start.ArgumentList.Add(carried);

        try
        {
            using var started = Process.Start(start);
        }
        catch (Win32Exception refused)
        {
            return new WindowAnswer(WindowOutcome.NotStarted, refused.Message);
        }

        _last = Stopwatch.GetTimestamp();

        return new WindowAnswer(
            WaitHandle.WaitAny([onScreen, cancelled.WaitHandle], Patience) == 0 ? WindowOutcome.Shown : WindowOutcome.NotSaid);
    }
}
