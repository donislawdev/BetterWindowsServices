using Bws.Core;

namespace Bws.Screens;

/// <summary>One line of the latest changes.</summary>
/// <param name="What">What changed, and who did it.</param>
/// <param name="When">When it did.</param>
public sealed record PaneChange(string What, string When);

/// <summary>What the log of Windows remembers of one service.</summary>
/// <param name="Latest">The changes shown now, the newest first.</param>
/// <param name="Word">Said beside the heading where there are none, or while they are being read.</param>
/// <param name="Reach">How far back the log goes, and what it does not say.</param>
/// <param name="Rest">The word of the button that shows the others, or nothing where all are shown.</param>
public sealed record PaneChanges(IReadOnlyList<PaneChange> Latest, string Word, string Reach, string Rest)
{
    internal static PaneChanges None { get; } = new([], string.Empty, string.Empty, string.Empty);

    /// <param name="read">What the log says, or null where this window reads no log.</param>
    /// <param name="most">How many are shown.</param>
    internal static PaneChanges Of(DetailSection? read, int most)
    {
        if (read is null)
        {
            return None;
        }

        var all = read.Lines.Count;

        return new(
            [.. read.Lines.Take(most).Select(line => new PaneChange(line.Value, line.Label))],
            read.Unread ? read.Note : all == 0 ? Texts.Of("gui.pane.changes.none") : string.Empty,
            read.Unread ? string.Empty : read.Note,
            all > most ? Texts.Of("gui.pane.changes.all", all) : string.Empty);
    }

    public bool Equals(PaneChanges? other) =>
        other is not null && (Word, Reach, Rest) == (other.Word, other.Reach, other.Rest) && Latest.SequenceEqual(other.Latest);

    public override int GetHashCode() => HashCode.Combine(Word, Reach, Rest);
}

/// <summary>The tags and the note an administrator gave a service. This program keeps them, Windows does not know them.</summary>
/// <param name="Tags">The tags, or nothing.</param>
/// <param name="Note">The note, or nothing.</param>
/// <param name="None">Said where there is neither.</param>
/// <param name="Act">The word of the button that opens them.</param>
public sealed record PaneNotes(string Tags, string Note, string None, string Act)
{
    internal static PaneNotes Nothing { get; } = new(string.Empty, string.Empty, string.Empty, string.Empty);

    internal static PaneNotes Of(ScmEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var (tags, note) = (Columns.Of("tags")!.Reads(entry), Columns.Of("note")!.Reads(entry));
        var any = tags.Length + note.Length > 0;

        return new(tags, note, any ? string.Empty : Texts.Of("gui.pane.notes.none"), any ? Texts.Of("gui.pane.change") : Texts.Of("gui.pane.add"));
    }
}

/// <summary>The program behind a service: the whole command, and whether its file is one Windows trusts.</summary>
/// <param name="Command">The command with its arguments, or why it is not known.</param>
/// <param name="Path">The file alone, to be copied. Nothing where it is not known.</param>
/// <param name="Signed">Who signed it, or why that is not known.</param>
/// <param name="Trusted">True where Windows trusts it, false where it does not, null while it is not known.</param>
public sealed record PaneFile(string Command, string Path, string Signed, bool? Trusted)
{
    internal static PaneFile None { get; } = new(string.Empty, string.Empty, string.Empty, null);

    /// <summary>
    /// Its folder may be opened. One on another computer may not, because this window does not reach over the network. A drive
    /// letter somebody gave to a share is not told apart, and <see cref="NetworkPath.LeavesThisMachine"/> says why.
    /// </summary>
    public bool OnThisComputer => Path.Length > 0 && !NetworkPath.LeavesThisMachine(Path);

    /// <param name="entry">The service.</param>
    /// <param name="reading">Whether its file is being looked at now.</param>
    internal static PaneFile Of(ScmEntry entry, bool reading)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var command = Columns.Of("binaryPath")!.Reads(entry);

        return command.Length == 0
            ? new(Texts.Of("gui.pane.file.none"), string.Empty, string.Empty, null)
            : new(
                command,
                entry.BinaryFile.ValueOr(null) ?? string.Empty,
                Signature(entry, reading),
                entry.Signature is { IsPresent: true, Value: { } signature } ? signature.Status == SignatureStatus.Trusted : null);
    }

    private static string Signature(ScmEntry entry, bool reading)
    {
        if (entry.Signature is not { IsPresent: true, Value: { } signature })
        {
            return reading ? Texts.Of("gui.pane.signed.reading") : Texts.Of("gui.pane.signed.unread", CellFaces.SignatureLabel(entry.Signature));
        }

        var said = signature.Status switch
        {
            SignatureStatus.Trusted => Texts.Of("gui.pane.signed.by", signature.Publisher ?? Texts.Of("gui.cell.unknown")),
            SignatureStatus.NotSigned => Texts.Of("gui.pane.signed.not"),
            _ => Texts.Of("gui.pane.signed.distrusted", CellFaces.SignatureLabel(entry.Signature))
        };

        return entry.FileVersion is { IsPresent: true, Value: { Length: > 0 } version } ? Texts.Of("gui.pane.signed.version", said, version) : said;
    }
}
