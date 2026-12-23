namespace Bws.Core.Snapshots;

/// <summary>
/// What a difference is about, for a person reading a comparison - owner's decision of 2026-12-22.
///
/// <b>Why it exists, measured that day</b> on the owner's machine, one monthly Windows update between the
/// two sides: 962 lines of report over 276 changed entries, of which 247 differed only because the
/// update had put a newer file under them and 15 because somebody or something had changed a setting.
/// The one line worth reading stood among five hundred lines of hashes.
///
/// <b>Not a contract, and not in the machine-readable comparison.</b> That document says
/// <see cref="DifferenceGroup"/>, whose two values are frozen in docs/02 - a third one there would break
/// every script reading it. The order here is the order a person is shown them in.
/// </summary>
public enum DifferenceKind
{
    /// <summary>How the entry is set up: its start type, account, command, recovery and the rest.</summary>
    Setting,

    /// <summary>The file the entry runs is another one, and the setting pointing at it is the same.</summary>
    ProgramFile,

    /// <summary>What was running at each of the two moments - never drift.</summary>
    RunningState
}

/// <summary>The one rule deciding a <see cref="DifferenceKind"/>, for the report and the window alike.</summary>
internal static class DifferenceKinds
{
    /// <summary>The five fields read from the file an entry runs rather than from the manager.</summary>
    private static readonly string[] OfTheFile = ["binaryFile", "binaryHash", "binaryOnDisk", "fileVersion", "signature"];

    private const string Command = "binaryPath";

    private const string DriverStore = @"\DriverStore\FileRepository\";

    /// <summary>How many hexadecimal digits end the name of a folder in the driver store.</summary>
    private const int Digits = 16;

    internal static DifferenceKind Of(FieldDifference difference) =>
        difference.Group == DifferenceGroup.RunningState ? DifferenceKind.RunningState
        : OfTheFile.Contains(difference.Field, StringComparer.Ordinal) || Restaged(difference) ? DifferenceKind.ProgramFile
        : DifferenceKind.Setting;

    /// <summary>
    /// Whether this is the command of a driver whose package Windows put into the driver store again -
    /// the same package and the same file, in a folder with another number at its end.
    ///
    /// <b>The one case where a changed command is not a changed setting.</b> Windows names that folder after
    /// the contents of the package, so a newer driver always comes with a new path, and nobody typed it.
    /// <b>Everything else that looks like an update stays a setting</b> - a folder named after a version, the
    /// way browsers and Defender do it, is somebody's installer writing a new command, and telling that from
    /// somebody pointing the entry at a file of their own would be a guess.
    /// </summary>
    internal static bool Restaged(FieldDifference difference) =>
        difference.Field == Command
        && Package(difference.Before) is { } was
        && Package(difference.After) is { } now
        && was == now;

    /// <summary>
    /// A command inside the driver store without the number that ends the folder, or nothing when it is
    /// not one. What stands before the store and the package compare without case, the way paths do. What
    /// follows compares exactly, because it holds the arguments too.
    ///
    /// <b>Looked for only in the part that names the file.</b> A program handed a path in the store as an
    /// argument has that path because somebody typed it, so another one is another setting.
    /// </summary>
    private static (string Store, string Package, string Tail)? Package(string? command)
    {
        if (command is null)
        {
            return null;
        }

        var at = command.IndexOf(DriverStore, 0, SnapshotDiff.FileEnds(command), StringComparison.OrdinalIgnoreCase);

        if (at < 0)
        {
            return null;
        }

        var folder = command[(at + DriverStore.Length)..];
        var end = folder.IndexOf('\\', StringComparison.Ordinal);
        var number = end - Digits;

        if (number < 2 || folder[number - 1] != '_' || !folder.AsSpan(number, Digits).ContainsOnlyHexDigits())
        {
            return null;
        }

        return (command[..at].ToUpperInvariant(), folder[..(number - 1)].ToUpperInvariant(), folder[end..]);
    }

    private static bool ContainsOnlyHexDigits(this ReadOnlySpan<char> text)
    {
        foreach (var letter in text)
        {
            if (!char.IsAsciiHexDigit(letter))
            {
                return false;
            }
        }

        return true;
    }
}
