using Bws.Core.Planning;
using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// One card on the Tools page: what it is about, what pressing it does, what it will do to the machine, the line
/// that does the same from a terminal, and whether it can be pressed now.
///
/// <b>Two kinds since 2026-12-23</b>, when the first tool that only reads arrived: a <see cref="QuickFixCard"/>
/// opens a plan, a <see cref="DriverCheckCard"/> opens an answer. The page draws both with one template, and what a
/// press opens is decided by the kind (ToolDoors).
/// </summary>
public abstract class ToolCard : Observable
{
    /// <summary>What it is about, as somebody who has the problem would say it.</summary>
    public abstract string Title { get; }

    /// <summary>What pressing it does.</summary>
    public abstract string What { get; }

    /// <summary>The same thing from a terminal, small at the card's foot (owner's decision T-h).</summary>
    public abstract string Command { get; }

    /// <summary>What pressing it will and will not do to the machine, said before the press.</summary>
    public abstract string Effect { get; }

    /// <summary>Whether it can be pressed now. When it cannot, <see cref="Hint"/> says why.</summary>
    public virtual bool Available => true;

    /// <summary>
    /// What the card says to somebody pointing at it: what will open, or why nothing can. Shown on a grey
    /// card too - ShowOnDisabled, `docs/10` trap 14 - because a reason that only exists while the card is
    /// live is a reason nobody reads.
    /// </summary>
    public abstract string Hint { get; }

    internal void Rethink()
    {
        Raise(nameof(Available));
        Raise(nameof(Hint));
    }
}

/// <summary>
/// One quick fix as a card.
///
/// <b>Pressing it opens the ordinary plan sheet and nothing else</b> - the same sheet the list's Restart
/// button opens, with the dependants already asked for and a sentence saying where it came from. What
/// changes the machine is still the one button at the foot of that sheet (rule 1 of the project notes).
/// </summary>
public sealed class QuickFixCard : ToolCard
{
    private readonly Func<string, string?> _unavailable;
    private readonly Func<bool> _needsRights;

    internal QuickFixCard(QuickFix fix, Func<string, string?> unavailable, Func<bool> needsRights)
    {
        Fix = fix;
        _unavailable = unavailable;
        _needsRights = needsRights;
        Title = TitleOf(fix);
    }

    /// <summary>The fix behind the card.</summary>
    internal QuickFix Fix { get; }

    /// <inheritdoc />
    public override string Title { get; }

    /// <summary>What pressing it does, and - where Microsoft's page says less than a fix would like - only what the page says.</summary>
    public override string What => WhatOf(Fix);

    /// <inheritdoc />
    public override string Command => Fix.Typed;

    /// <summary>
    /// As the ideas report asked every card to say: it changes something, the plan comes first, and - in a
    /// window without the rights - that carrying it out needs an administrator. Said before the press rather
    /// than discovered on the sheet.
    /// </summary>
    public override string Effect => _needsRights() ? Texts.Of("gui.tools.fix.effect.unelevated") : Texts.Of("gui.tools.fix.effect");

    /// <inheritdoc />
    public override bool Available => _unavailable(Fix.ServiceName) is null;

    /// <inheritdoc />
    public override string Hint => _unavailable(Fix.ServiceName) ?? Texts.Of("gui.tools.fix.hint", Fix.ServiceName);

    /// <summary>
    /// What the card asks for: a restart of its service with the dependants, opened on a sheet of its own
    /// with a sentence saying it came from this card - the sheet has no other way to know.
    /// </summary>
    internal NamedAsk Ask => new(Fix.Ask.Kind, Fix.ServiceName, string.Empty, Texts.Of("gui.tools.fix.because", Title), Fix.Ask.IncludeDependents);

    /// <summary>
    /// An arm per fix with its key written out - a key chosen into a variable is invisible to the guard
    /// over text keys, the reason PlanWords gives - and a fix without words here refuses rather than
    /// drawing a card with nothing on it.
    /// </summary>
    private static string TitleOf(QuickFix fix) =>
        fix == QuickFixes.Printer ? Texts.Of("gui.tools.fix.printer")
        : fix == QuickFixes.Sound ? Texts.Of("gui.tools.fix.sound")
        : fix == QuickFixes.Indexing ? Texts.Of("gui.tools.fix.indexing")
        : fix == QuickFixes.Search ? Texts.Of("gui.tools.fix.search")
        : fix == QuickFixes.Downloads ? Texts.Of("gui.tools.fix.downloads")
        : fix == QuickFixes.SmartCard ? Texts.Of("gui.tools.fix.smartcard")
        : throw new ArgumentOutOfRangeException(nameof(fix), fix.Name, "No title is written for this fix.");

    private static string WhatOf(QuickFix fix) =>
        fix == QuickFixes.Printer ? Texts.Of("gui.tools.fix.printer.what")
        : fix == QuickFixes.Sound ? Texts.Of("gui.tools.fix.sound.what")
        : fix == QuickFixes.Indexing ? Texts.Of("gui.tools.fix.indexing.what")
        : fix == QuickFixes.Search ? Texts.Of("gui.tools.fix.search.what")
        : fix == QuickFixes.Downloads ? Texts.Of("gui.tools.fix.downloads.what")
        : fix == QuickFixes.SmartCard ? Texts.Of("gui.tools.fix.smartcard.what")
        : throw new ArgumentOutOfRangeException(nameof(fix), fix.Name, "No sentence is written for this fix.");
}

/// <summary>
/// The driver check as a card (docs/PROJEKT-INTEGRALNOSC-PAMIECI-20261223.md). <b>Always live</b>: it reads the
/// machine itself, so it neither waits for the list's reading nor falls with it.
/// </summary>
public sealed class DriverCheckCard : ToolCard
{
    /// <inheritdoc />
    public override string Title => Texts.Of("gui.memoryIntegrity.card");

    /// <inheritdoc />
    public override string What => Texts.Of("gui.memoryIntegrity.card.what");

    /// <inheritdoc />
    public override string Command => EquivalentCommand.ForTool(ToolCatalog.MemoryIntegrity.Name);

    /// <inheritdoc />
    public override string Effect => Texts.Of("gui.memoryIntegrity.card.effect");

    /// <inheritdoc />
    public override string Hint => Texts.Of("gui.memoryIntegrity.card.hint");
}
