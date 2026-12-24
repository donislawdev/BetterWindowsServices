using Bws.Core.Assistants;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The card on the settings page about AI assistants: how far they may go through <c>bws mcp</c>, and what to add to
/// an app so that it starts it.
///
/// <para>
/// <b>What is marked is what the file says, asked again after every press.</b> <c>bws mcp allow</c> writes the same file
/// from a terminal, and a write that was refused has to leave the mark where the file is and not where the press was.
/// </para>
/// <para>
/// <b>A file that cannot be used marks no line.</b> Marking "nothing" would say that the person chose it, and it would
/// leave no way to choose it: a press on a marked line changes nothing.
/// </para>
/// </summary>
public sealed class AssistantSettings : Observable
{
    private readonly AssistantHands _hands;
    private readonly string _reaches = SettingOption.NewGroup();
    private AssistantAccessReading _access;
    private AssistantApp _app = AssistantApps.All[0];
    private string? _program;

    internal AssistantSettings(AssistantHands hands)
    {
        ArgumentNullException.ThrowIfNull(hands);

        _hands = hands;
        _access = hands.Read();
        _program = hands.Program();
        Trouble = Said(_access);

        Reaches =
        [
            Reach(AssistantReach.Off, Texts.Of("gui.assistants.off"), Texts.Of("gui.assistants.off.what")),
            Reach(AssistantReach.Read, Texts.Of("gui.assistants.read"), Texts.Of("gui.assistants.read.what")),
            Reach(AssistantReach.Change, Texts.Of("gui.assistants.change"), Texts.Of("gui.assistants.change.what")),
            Reach(AssistantReach.Risky, Texts.Of("gui.assistants.risky"), Texts.Of("gui.assistants.risky.what"))
        ];

        var apps = SettingOption.NewGroup();

        Apps =
        [
            .. AssistantApps.All.Select(app => new SettingOption<AssistantApp>(
                app, apps, app.Name.Length > 0 ? app.Name : Texts.Of("gui.assistants.app.other"), null, app == _app, ChoseApp))
        ];
    }

    /// <summary>How far, from nothing to everything.</summary>
    public IReadOnlyList<SettingOption<AssistantReach>> Reaches { get; }

    /// <summary>The apps this program knows how to be added to, and any other.</summary>
    public IReadOnlyList<SettingOption<AssistantApp>> Apps { get; }

    /// <summary>
    /// Whose choice it is, in a window with administrator rights - which may run as another account than the person's,
    /// while the assistant runs as the person.
    /// </summary>
    public string? Account => _hands.Account is { } account ? Texts.Of("gui.assistants.account", account) : null;

    public bool SaysAccount => _hands.Account is not null;

    /// <summary>Why nothing is allowed although there is a file, or why the last press was not kept.</summary>
    public string? Trouble { get; private set; }

    public bool SaysTrouble => Trouble is not null;

    /// <summary>Whether adding an app makes sense yet - with nothing allowed it would only be refused.</summary>
    public bool CanConnect => _access.Reach != AssistantReach.Off;

    /// <summary>Whether bws.exe is there for the app to start.</summary>
    public bool HasProgram => CanConnect && _program is not null;

    public bool SaysNoProgram => CanConnect && _program is null;

    public string NoProgram => Texts.Of("gui.assistants.noProgram", _hands.Folder);

    /// <summary>Where the text goes, in the words of the app that was picked.</summary>
    public string Steps => StepsOf(_app);

    /// <summary>What to add to the app.</summary>
    public string Snippet => _program is null ? string.Empty : AssistantApps.Snippet(_app, _program);

    /// <summary>Asks the file and the folder again - when the page comes on screen, and after a press.</summary>
    internal void Rethink() => Rethink(null);

    private void Rethink(string? refused)
    {
        _access = _hands.Read();
        _program = _hands.Program();
        Trouble = refused ?? Said(_access);

        foreach (var option in Reaches)
        {
            option.Mark(IsMarked(option.Value));
        }

        // Every sentence on the card follows from the three things read above.
        Raise(string.Empty);
    }

    /// <summary>Without the reason, which the core has in English only: the way out is the same for all of them, and bws mcp status says it.</summary>
    private static string? Said(AssistantAccessReading access) => access.Fault is null ? null : Texts.Of("gui.assistants.fault");

    private bool IsMarked(AssistantReach reach) => _access.Fault is null && _access.Reach == reach;

    private SettingOption<AssistantReach> Reach(AssistantReach reach, string label, string what) =>
        new(reach, _reaches, label, what, IsMarked(reach), option => Rethink(_hands.Allow(option.Value)));

    private void ChoseApp(SettingOption<AssistantApp> option)
    {
        _app = option.Value;
        Raise(nameof(Steps));
        Raise(nameof(Snippet));
    }

    private static string StepsOf(AssistantApp app) =>
        app == AssistantApps.ClaudeDesktop ? Texts.Of("gui.assistants.steps.claudeDesktop")
        : app == AssistantApps.ClaudeCode ? Texts.Of("gui.assistants.steps.claudeCode")
        : app == AssistantApps.VsCode ? Texts.Of("gui.assistants.steps.vsCode")
        : app == AssistantApps.Codex ? Texts.Of("gui.assistants.steps.codex")
        : app == AssistantApps.GeminiCli ? Texts.Of("gui.assistants.steps.geminiCli")
        : Texts.Of("gui.assistants.steps.other");
}

/// <summary>
/// What the card asks and where its one change goes. Read: what the file says now. Allow: writes the choice, and
/// answers with why it could not. Program: the whole path of bws.exe, null when it is not beside this window. Folder:
/// the folder it was looked for in. Account: who this window runs as, null in a window without administrator rights,
/// which runs as the person who started it.
/// </summary>
internal sealed record AssistantHands(
    Func<AssistantAccessReading> Read, Func<AssistantReach, string?> Allow, Func<string?> Program, string Folder, string? Account);
