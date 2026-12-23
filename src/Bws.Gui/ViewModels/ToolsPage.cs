using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What the Tools tab holds: a section per tool, and in it the cards somebody can press - the window half
/// of <see cref="ToolCatalog"/>, `docs/PROJEKT-TOOLS-20261020.md`.
///
/// <b>Knows nothing about WPF</b>, so a test can ask what the page says and which cards can be pressed
/// without opening a window. Whether the page is ON SCREEN is not here but in the bar of tabs
/// (<see cref="Tabs"/>), because putting it there or away moves the rest of the window.
///
/// <b>A section per tool in the catalogue, built by an arm per tool</b>, and an arm that is missing
/// refuses rather than drawing a blank section - the window's half of "every tool in both interfaces",
/// held by a test walking the catalogue. The command line holds the other half the same way.
/// </summary>
public sealed class ToolsPage
{
    private readonly Func<bool> _everRead;
    private readonly Func<bool> _failed;
    private readonly Func<string, bool> _has;

    /// <param name="everRead">Whether any reading of the machine has arrived.</param>
    /// <param name="failed">Whether the last reading failed outright.</param>
    /// <param name="has">Whether the reading holds an entry of this name.</param>
    /// <param name="needsRights">
    /// Whether this window runs without administrator rights, which every fix needs at its foot - asked
    /// rather than handed over, for the reason Readings gives about Says: a test replaces it after this runs.
    /// </param>
    /// <param name="memoryIntegrity">The driver check, whose answer takes the place of the cards while it is up.</param>
    internal ToolsPage(
        Func<bool> everRead, Func<bool> failed, Func<string, bool> has, Func<bool> needsRights, MemoryIntegrityChecking memoryIntegrity)
    {
        MemoryIntegrity = memoryIntegrity;
        _everRead = everRead;
        _failed = failed;
        _has = has;
        Sections = [.. ToolCatalog.All.Select(tool => SectionFor(tool, WhyNot, needsRights))];
    }

    /// <summary>The sections, in the catalogue's order.</summary>
    public IReadOnlyList<ToolSection> Sections { get; }

    /// <summary>Which drivers Windows would block with Memory integrity on - the work, and the answer while it is up.</summary>
    public MemoryIntegrityChecking MemoryIntegrity { get; }

    /// <summary>
    /// Asks every card again whether it can be pressed - after a reading, because what decides it is
    /// whether the machine has the entry, and a reading is when that can change.
    /// </summary>
    internal void Rethink()
    {
        foreach (var card in Sections.SelectMany(section => section.Cards))
        {
            card.Rethink();
        }
    }

    /// <summary>
    /// Why a card for this entry cannot be pressed, or nothing when it can.
    ///
    /// <b>Before the first reading, because the plan looks entries up in what was read</b> - MainViewModel.PlanAsync
    /// hands it every row the window holds - so a card pressed during the first second would be told the
    /// machine has no such service. <b>And when the reading has no such entry</b>, which is a real machine: a
    /// Server core installation without the audio services, a virtual machine without a font cache.
    ///
    /// <b>A first reading that FAILED is not "waiting"</b> - it is a window with nothing to plan against until a
    /// reading succeeds, and the card says that rather than promising a reading that is not coming.
    /// </summary>
    private string? WhyNot(string serviceName)
    {
        if (!_everRead())
        {
            return _failed() ? Texts.Of("gui.tools.unavailable.unread") : Texts.Of("gui.tools.unavailable.reading");
        }

        return _has(serviceName) ? null : Texts.Of("gui.tools.unavailable.missing", serviceName);
    }

    private static ToolSection SectionFor(Tool tool, Func<string, string?> unavailable, Func<bool> needsRights) =>
        tool == ToolCatalog.Fix
            ? new ToolSection(
                Texts.Of("gui.tools.fix.heading"),
                Texts.Of("gui.tools.fix.what"),
                [.. QuickFixes.All.Select(fix => new QuickFixCard(fix, unavailable, needsRights))])
        : tool == ToolCatalog.MemoryIntegrity
            ? new ToolSection(
                Texts.Of("gui.memoryIntegrity.heading"),
                Texts.Of("gui.memoryIntegrity.what"),
                [new DriverCheckCard()])
        : throw new ArgumentOutOfRangeException(nameof(tool), tool.Name, "No section is drawn for this tool.");
}

/// <summary>
/// One tool on the page: its heading, what it is for, and its cards. Public because WPF cannot see an
/// internal type from outside this assembly - the reason <see cref="PlanLine"/> gives.
/// </summary>
public sealed class ToolSection(string heading, string what, IReadOnlyList<ToolCard> cards)
{
    public string Heading { get; } = heading;

    public string What { get; } = what;

    public IReadOnlyList<ToolCard> Cards { get; } = cards;
}
