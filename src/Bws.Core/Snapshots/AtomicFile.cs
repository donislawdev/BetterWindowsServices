using System.Text;

namespace Bws.Core.Snapshots;

/// <summary>
/// Writes a file the user cares about, or leaves what was there alone.
///
/// `ADR-18`, and the reason it is a decision rather than a habit: a snapshot interrupted
/// halfway is **worse than no snapshot at all**. It looks like data, it is not data, and in
/// an audit tool it goes into a comparison as a false truth. The same goes for
/// configuration - somebody who lost their tags because a process died mid-write does not
/// come back to the tool.
///
/// So the content is written beside the target and then moved over it in one step. A
/// process that dies at any point leaves either the old file or a temporary one, never a
/// half-written target. On success nothing temporary remains.
///
/// <b>WHICH KIND OF DEATH, said out loud since 2026-08-03 because the sentence above does not
/// cover them all.</b> A process that is killed, that throws, or that is ended by Ctrl+C is
/// covered exactly as written. **A power failure or a system crash is not.** Nothing here forces
/// the content to the disk before the rename, so the file system is free to make the rename
/// durable while the bytes are not - and what comes back is a file with the right name, the
/// right timestamp and no content, which is the very thing this class exists to prevent.
///
/// Not fixed, and that is a decision rather than an oversight: writing through would cost every
/// snapshot a flush to buy a case nobody here has met. Written down so that the next person to
/// read the promise above knows where it stops, because a promise with an unstated edge is worse
/// than a smaller promise.
///
/// One path for every file the tool writes, built once here rather than separately in each
/// place that writes something. `ADR-18` says that too, and the reason is that the second
/// implementation is the one that forgets a step.
///
/// **Directories are not invented.** Writing into a directory that does not exist is an
/// error and stays one, because a tool that creates a tree from a mistyped path has
/// scattered somebody's files somewhere they will not look.
/// </summary>
public static class AtomicFile
{
    /// <summary>
    /// UTF-8 without a byte order mark, and Unix line endings.
    ///
    /// Both so that the file diffs cleanly, which is what `ADR-6` promises. A mark at the
    /// front makes the first line differ from every tool's idea of the first line, and
    /// carriage returns make a file written here differ from the same file written on
    /// anything else - neither of which is a fact about any service.
    /// </summary>
    private static readonly UTF8Encoding Encoding = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// <c>ERROR_ALREADY_EXISTS</c> and <c>ERROR_FILE_EXISTS</c> as the <see cref="IOException"/> carries them -
    /// what a move that may not replace says when something stands at the target. Measured 2026-10-27 on .NET
    /// 10.0.13: a file there and a folder there both answer the first.
    /// </summary>
    private const int AlreadyExists = unchecked((int)0x800700B7);

    private const int FileExists = unchecked((int)0x80070050);

    /// <summary>
    /// Puts the text at the path, atomically, replacing whatever file stands there.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
    public static void Write(string path, string content) => Land(path, content, replace: true, beforeMove: null);

    /// <summary>
    /// <see cref="Write(string, string)"/> with one step on the temporary file before it is moved over
    /// the target - for a file whose permissions have to be right from the moment it exists under its
    /// name. The move keeps the temporary file's own list, so whatever the step gives it is what the
    /// file has. Measured 2026-12-01 (<c>tools/vm-service/notes-read-probe.ps1</c>, W1 and W4): without
    /// the step an entry the old file carried is gone after the move.
    /// </summary>
    public static void Write(string path, string content, Action<string> beforeMove)
    {
        ArgumentNullException.ThrowIfNull(beforeMove);

        Land(path, content, replace: true, beforeMove);
    }

    /// <summary>
    /// Puts the text at the path, atomically, only if nothing stands there at the moment it lands - false,
    /// with nothing written and nothing left beside it, when something does.
    ///
    /// <b>Since 2026-10-27, logic report R11.</b> Every caller that may not replace asks first whether
    /// something is there, and the answer was true only until the move: two runs writing one name, or a
    /// file appearing while the machine was read, slipped between the question and a move that always
    /// replaced. The refusal now lives in the move itself, which Windows makes in one step.
    ///
    /// <b>Where "nothing left beside it" stops</b>, said because the sentence above is a promise: the
    /// temporary file is deleted the way every failure here deletes it, and a delete that something else
    /// refuses at that instant is not reported (<see cref="Delete"/> says why). Something would have to
    /// hold, at that instant, a file this method created microseconds earlier under a random name.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
    public static bool WriteNew(string path, string content) => Land(path, content, replace: false, beforeMove: null);

    private static bool Land(string path, string content, bool replace, Action<string>? beforeMove)
    {
        var full = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(full);

        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(
                $"There is no directory at '{directory}', so nothing was written to '{full}'.");
        }

        // Beside the target rather than in the system temporary directory, because the move
        // at the end has to be a rename within one volume to be a single step. Across
        // volumes it becomes a copy and a delete, which is exactly the halfway state this
        // exists to prevent.
        // The identifier is formatted with a provider named rather than left to the machine's
        // culture. It cannot matter for a GUID - "N" is hexadecimal either way - and it is
        // written out so that the rule holds without exceptions: no format specifier inside an
        // interpolated string in shipped code. One that cannot matter and one that mattered a
        // great deal were the only two in the product, and telling them apart by eye is exactly
        // the judgement a guard exists to remove.
        var identifier = Guid.NewGuid().ToString("N", System.Globalization.CultureInfo.InvariantCulture);
        var beside = Path.Combine(directory, "." + Path.GetFileName(full) + "." + identifier + ".tmp");

        // Written beside and moved over, never straight into the target. No test in this
        // project can tell the difference - verified by replacing these two lines with a
        // direct write, which left all 383 of them green - because the gap only exists while
        // the process is inside the write, and that is microseconds wide. What is guarded is
        // the observable half: that nothing temporary survives a successful write.
        try
        {
            File.WriteAllText(beside, content, Encoding);
            beforeMove?.Invoke(beside);
            File.Move(beside, full, overwrite: replace);

            return true;
        }
        catch (IOException refused) when (!replace)
        {
            // The temporary file goes either way, for the reason the clause below gives.
            Delete(beside);

            // Something got there first, and it stays exactly as it was - the caller is told, and says
            // so. Any other refusal of the move is the caller's to hear about as it was.
            if (refused.HResult is AlreadyExists or FileExists)
            {
                return false;
            }

            throw;
        }
        catch
        {
            // The target is untouched either way. What must not be left behind is the
            // temporary file, which would otherwise accumulate beside somebody's snapshots
            // with a name they cannot explain.
            Delete(beside);
            throw;
        }
    }

    /// <summary>
    /// Moves a file aside instead of deleting it, and says where it went.
    ///
    /// For the file that cannot be read back. `ADR-18` asks for quarantine rather than
    /// deletion, and the reason is that a corrupt snapshot is sometimes the only remaining
    /// trace of what was there - overwriting it destroys evidence in a tool whose whole
    /// purpose is keeping evidence.
    /// </summary>
    public static string Quarantine(string path, IClock clock)
    {
        var full = Path.GetFullPath(path);
        var stamp = clock.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var aside = $"{full}.unreadable-{stamp}";

        // A second failure in the same second would otherwise overwrite the first file set
        // aside, which is the one thing this must never do.
        for (var attempt = 2; File.Exists(aside); attempt++)
        {
            aside = $"{full}.unreadable-{stamp}-{attempt}";
        }

        File.Move(full, aside);

        return aside;
    }

    private static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Already gone, or held by something. Either way the original failure is what
            // the caller needs to hear about, and losing it behind a tidying-up error would
            // replace a real reason with a meaningless one.
        }
        catch (UnauthorizedAccessException)
        {
            // The same answer when Windows says no instead: what went wrong first is what is reported.
        }
    }
}
