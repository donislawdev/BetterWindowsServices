using Bws.Core.Assistants;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// Whether this start of the window asks Windows for administrator rights before anything else - the box on
/// the settings page, `docs/PROJEKT-START-I-ADMIN-20261208.md`, owner's decisions D2 and D3 of 2026-12-08.
///
/// <para>
/// <b>ASKED BY THE WINDOW ITSELF, IN Program.Main, AND NOT BY A MANIFEST OR A FLAG OF WINDOWS.</b> `ADR-7`
/// keeps the window starting without a prompt, so a look at the list needs no answer to anything - the box is
/// somebody choosing the prompt for themselves, and unticking it brings the old start back. A manifest cannot
/// be switched off by a setting. The compatibility flag of Windows is a key in somebody else's mechanism that
/// outlives an uninstall and belongs to one path. A scheduled task with the highest rights would hand this
/// window with rights to any program of the account without a prompt. The design document weighs the four.
/// </para>
/// <para>
/// <b>Never twice in one piece of work.</b> A start this box asked for carries <see cref="Argument"/> and
/// never asks again - which is what keeps a Windows that hands back no rights from a loop of starts. A window
/// restarted by "Restart now" or "Restart as admin" carries the hand-over and does not ask either: the person
/// has answered once already. The catalogue never asks, because it reads nothing from the machine. <b>And a window
/// an assistant opened with a plan does not ask</b>: a question of Windows with no plan behind it is one somebody
/// answers yes to without knowing what it is for, so the plan comes first and its own button asks.
/// </para>
/// <para>
/// <b>Nothing here is a door for anybody else.</b> The argument can only switch the question off. The box is
/// in a file any program of the account can change, and what that gives such a program is a prompt naming this
/// program, which it could ask Windows for on its own. A window that already has the rights never reads the
/// box for this decision. `docs/09` has the row.
/// </para>
/// <para>
/// <b>Program.Main calls this before anything of WPF exists</b>, and nothing here loads any of it: the two
/// other arguments are constants, which the compiler writes in as text, and the sentence comes from
/// <see cref="Texts"/>, which reads a JSON resource.
/// </para>
/// </summary>
internal static class StartupRights
{
    /// <summary>What a start asked for by the box carries. Written by this program for itself, like the hand-over.</summary>
    internal const string Argument = "--rights-asked";

    /// <summary>
    /// Whether this start asks: no rights yet, nothing on the command line saying it is a restart, the catalogue or
    /// a plan of an assistant, and the box ticked. The box last, because reading it reads a file and the rest is free.
    /// </summary>
    /// <param name="wanted">Whether the box is ticked in the file - asked only when everything else says yes.</param>
    internal static bool Asks(bool elevated, IReadOnlyList<string> arguments, Func<bool> wanted)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(wanted);

        return !elevated
            && !arguments.Any(argument => argument is Argument or HandOver.Argument or App.CatalogueAsked or AssistantProposal.Argument)
            && wanted();
    }

    /// <summary>The arguments the start with rights gets: these, word for word, with the mark in front.</summary>
    internal static IReadOnlyList<string> Marked(IReadOnlyList<string> arguments) => [Argument, .. arguments];

    /// <summary>
    /// What the window says when a start the box asked for came up without rights anyway, or nothing. Windows
    /// can hand back an ordinary process to a prompt it did not show, and saying so is what tells that apart
    /// from a box that was never read.
    /// </summary>
    internal static string? Unanswered(bool elevated, IReadOnlyList<string> arguments) =>
        !elevated && arguments.Contains(Argument, StringComparer.Ordinal) ? Texts.Of("gui.rights.notGiven") : null;
}
