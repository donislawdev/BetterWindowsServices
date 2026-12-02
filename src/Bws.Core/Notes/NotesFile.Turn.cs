using System.Diagnostics;

namespace Bws.Core.Notes;

/// <summary>
/// The turn every change of the tags and notes file takes, from its read to its write - so two changes
/// made at once both land. A file of its own because NotesFile stood near the length ceiling.
/// </summary>
public static partial class NotesFile
{
    /// <summary>The file a change holds open, alone, from its read to its write (<see cref="Turn"/>).</summary>
    public const string LockName = "bws-notes.lock";

    /// <summary>
    /// How long a change waits for another one to finish. A change holds its turn for milliseconds, so ten
    /// seconds is a script running many at once, not a slow disk - and past it the answer is a refusal,
    /// never a write that skipped the wait.
    /// </summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(50);

    private const int SharingViolation = unchecked((int)0x80070020);

    /// <summary>
    /// The turn of one change: the lock file, opened by this change alone and held from its read to its
    /// write - or null, with why there is none. Without it two changes made at once each read the same
    /// book, and the second write drops what the first added while both say they are done.
    ///
    /// <b>A file in the folder rather than a named lock of the system</b>, because only an administrator
    /// can make a file in the folder, while anybody can make a named lock first and hold it. A change
    /// that dies lets go with its handle, so nothing is left to clear. Readers do not wait: the file they
    /// read is replaced whole, never written in place.
    /// </summary>
    private static FileStream? Turn(string home, TimeSpan patience, out NotesWriting waited)
    {
        var path = Path.Combine(home, LockName);
        var clock = Stopwatch.StartNew();
        var (turn, refused) = Take(path);

        while (turn is null && refused!.HResult == SharingViolation && clock.Elapsed < patience)
        {
            Thread.Sleep(Pause);
            (turn, refused) = Take(path);
        }

        waited = turn is not null
            ? new NotesWriting(null, null, null, string.Empty)
            : new NotesWriting(null, null, refused!.HResult == SharingViolation ? NotesFault.Busy : NotesFault.Unwritable, refused.Message);

        return turn;
    }

    /// <summary>One try at the lock file - opened for this change alone, or what refused it.</summary>
    private static (FileStream? Turn, Exception? Refused) Take(string path)
    {
        try
        {
            return (new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None), null);
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return (null, refused);
        }
    }
}
