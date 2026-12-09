using System.Diagnostics;
using Bws.Core.Snapshots;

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
    /// How long a change waits for others, counted once from its start: another change holding its turn,
    /// and then a reader holding the file at the moment it is replaced (<see cref="Land"/>). Both hold for
    /// milliseconds, so ten seconds is a script running many at once, not a slow disk - and past it the
    /// answer is a refusal, never a write that skipped the wait.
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
    /// read is replaced whole, never written in place. A reader does hold up the replacing, for as long
    /// as it has the file open - <see cref="Land"/> waits for it.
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

    /// <summary>
    /// The new text moved over the file, waiting while somebody holds the file open - or what refused it
    /// once the patience left is spent.
    ///
    /// <b>A reader refuses the move.</b> Measured 2026-12-09 on Windows Server 2025
    /// (<c>tools/vm-service/notes-race-probe.ps1</c>): a file open for reading refuses the move that replaces
    /// it with "Access to the path is denied", and so does one opened with FileShare.Delete beside
    /// FileShare.Read, so opening readers differently would not help. Of two bws tag started together one
    /// was refused that way in 3 of 20 rounds - the other was reading the file for its listing - and said
    /// nothing was changed. The reader is gone in the milliseconds a read takes, so the change waits for it
    /// as it waits for its turn.
    ///
    /// <b>Only inside the turn</b>, so no other change can be the one holding the file, and only for the two
    /// refusals an open file gives. A file that refuses for longer is reported as Windows put it.
    ///
    /// <b>On the change's own clock</b>, started before it waited for its turn, so the patience is spent once
    /// for the whole change rather than started again here. One try is always made, and the pauses between
    /// tries end where the patience does, so the answer comes at most one try after it.
    /// </summary>
    private static Exception? Land(string path, string text, Stopwatch clock, TimeSpan patience, Action? heldUp)
    {
        var first = true;

        while (true)
        {
            var refused = Write(path, text);
            var left = patience - clock.Elapsed;

            if (refused is null || !HeldOpen(refused) || left <= TimeSpan.Zero)
            {
                return refused;
            }

            if (first)
            {
                heldUp?.Invoke();
                first = false;
            }

            Thread.Sleep(left < Pause ? left : Pause);
        }
    }

    /// <summary>One try at writing the file - nothing when it landed, or what refused it.</summary>
    private static Exception? Write(string path, string text)
    {
        try
        {
            AtomicFile.Write(path, text, UsersMayRead);

            return null;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return refused;
        }
    }

    /// <summary>The two refusals of a move over a file that somebody has open.</summary>
    private static bool HeldOpen(Exception refused) =>
        refused is UnauthorizedAccessException || refused.HResult == SharingViolation;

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
