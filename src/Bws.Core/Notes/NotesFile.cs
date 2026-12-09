using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace Bws.Core.Notes;

/// <summary>Why the tags and notes file was not read or not written.</summary>
public enum NotesFault
{
    /// <summary>Windows refused to open it, or it went while being read.</summary>
    Unreadable,

    /// <summary>
    /// The folder or the file is not one only administrators can change - or, without elevation, who
    /// can change it could not be read. Tags steer what a write command picks, so a file somebody else
    /// could have written is not used.
    /// </summary>
    NotTrusted,

    /// <summary>Larger than <see cref="NotesFile.Biggest"/>.</summary>
    TooBig,

    /// <summary>Not UTF-8.</summary>
    NotUtf8,

    /// <summary>Not a tags and notes file this build reads.</summary>
    NotNotes,

    /// <summary>Written by a build with a newer schema.</summary>
    Newer,

    /// <summary>The folder could not be made or the file could not be written - usually no elevation.</summary>
    Unwritable,

    /// <summary>Another change held its turn for longer than <see cref="NotesFile.Patience"/>.</summary>
    Busy
}

/// <summary>
/// What reading the tags and notes file found: the book, nothing (no file - nobody has tagged anything
/// on this machine), or a fault with the Windows code behind it and a detail for the record.
/// </summary>
public sealed record NotesReading(NotesBook? Book, NotesFault? Fault, int ErrorCode, string Detail)
{
    public static NotesReading Nothing { get; } = new(null, null, 0, string.Empty);
}

/// <summary>What a change of one entry's notes did: the notes before and after, or why nothing was written.</summary>
public sealed record NotesWriting(ServiceNotes? Before, ServiceNotes? After, NotesFault? Fault, string Detail);

/// <summary>
/// The tags and notes file of this machine, <c>&lt;drive of Windows&gt;\ProgramData\BetterWindowsServices\bws-notes.json</c>
/// - one file for every administrator of the server, read with or without elevation and changed only
/// with it. Owner's decisions D2 and D6 of 2026-12-01, measured that day on the throwaway machine with
/// <c>tools/vm-service/notes-read-probe.ps1</c> (<c>docs/PROJEKT-WYGODA-556-20261201.md</c>, 10).
///
/// <para>
/// <b>Read without elevation through a folder the account may not list.</b> The file carries an entry
/// letting the users of the machine read it, and opening it by its full path passes the folder because
/// every account holds "bypass traverse checking" - measured: with that privilege taken away nothing
/// inside is reached. The folder lets them read its list and nothing more (D6), which is what lets a
/// reader without elevation judge it.
/// </para>
/// <para>
/// <b>The folder is judged before anything in it is touched</b> - owner's decision D7 of 2026-12-02. A
/// folder somebody else made can lead anywhere, a share on another machine included, and opening a file
/// through it would hand that machine the sign-in of whoever runs this before any check said no. So the
/// folder first, as the administrators' folder (<see cref="AdministratorsFolder.OnlyAdministratorsOwnAndCanChange"/>),
/// and only once it passes is the file opened, judged, and read from that same handle. Once the folder
/// passes, only an administrator can have put anything in it. No folder is no tags. A folder that is
/// there and cannot be judged is a refusal, file or no file, because looking inside it for a file would
/// be the very step this avoids.
/// </para>
/// <para>
/// <b>The price, and who pays it:</b> a reader without elevation and a folder made by a version before
/// D6, which that reader cannot judge. Every change heals such a folder, and so does the window of this
/// version when it starts as administrator (<see cref="AdministratorsFolder.Prepare"/>).
/// </para>
/// </summary>
public static partial class NotesFile
{
    public const string Name = "bws-notes.json";

    /// <summary>The ceiling of the file in bytes, the one the window's preferences file has.</summary>
    public const long Biggest = 1024 * 1024;

    private const int TooLargeCode = 223;

    private const int InvalidDataCode = 13;

    private const char ByteOrderMark = (char)0xFEFF;

    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly SecurityIdentifier Users = new(WellKnownSidType.BuiltinUsersSid, null);

    public static string PathIn(string home) => Path.Combine(home, Name);

    public static NotesReading Read(string home)
    {
        ArgumentNullException.ThrowIfNull(home);

        if (AdministratorsFolder.Inspect(home, top: true) is { Fault: not null } folder)
        {
            return Gone(home) ? NotesReading.Nothing : Distrusted(folder);
        }

        var path = PathIn(home);
        using var stream = Open(path, out var unopened);

        if (stream is null)
        {
            return unopened;
        }

        if (AdministratorsFolder.Inspect(path) is { Fault: not null } file)
        {
            return Distrusted(file);
        }

        if (stream.Length > Biggest)
        {
            return new NotesReading(null, NotesFault.TooBig, TooLargeCode, path);
        }

        try
        {
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);

            return new NotesReading(NotesJson.Read(Text(bytes)), null, 0, string.Empty);
        }
        catch (DecoderFallbackException broken)
        {
            return new NotesReading(null, NotesFault.NotUtf8, InvalidDataCode, broken.Message);
        }
        catch (NotesContentException wrong)
        {
            return new NotesReading(null, wrong.Fault, InvalidDataCode, wrong.Message);
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return Failed(NotesFault.Unreadable, refused);
        }
    }

    /// <summary>
    /// Changes one entry's notes. Elevated only in practice - the folder and the file refuse everybody
    /// else - and every refusal comes back as a fault rather than an exception.
    ///
    /// <b>A file that cannot be read is never written over</b>: the change would replace everybody
    /// else's notes with this one entry's. The file is read again here, inside the turn every change
    /// takes (<see cref="Turn"/>), so two changes made in the same second both keep theirs.
    /// </summary>
    public static NotesWriting Change(string home, string serviceName, Func<ServiceNotes, ServiceNotes> change) =>
        Change(home, serviceName, change, Patience);

    /// <summary>The same, waiting for others at most <paramref name="patience"/> - a test's own wait.</summary>
    /// <param name="heldUp">
    /// What happens the first time a reader holds the replacing up - nothing, everywhere but in a test, which
    /// lets its reader go only then. Without it the test could not tell a change that waited for the reader
    /// from one that simply started after the reader was gone.
    /// </param>
    internal static NotesWriting Change(string home, string serviceName, Func<ServiceNotes, ServiceNotes> change, TimeSpan patience, Action? heldUp = null)
    {
        ArgumentNullException.ThrowIfNull(home);
        ArgumentNullException.ThrowIfNull(serviceName);
        ArgumentNullException.ThrowIfNull(change);

        if (AdministratorsFolder.Prepare(home) is { Fault: { } fault } check)
        {
            return new NotesWriting(null, null, fault == UnpackingFault.NotMade ? NotesFault.Unwritable : NotesFault.NotTrusted, check.Path + " " + (check.Cause ?? fault.ToString()));
        }

        try
        {
            AdministratorsFolder.LetUsersReadTheList(home);
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return new NotesWriting(null, null, NotesFault.Unwritable, refused.Message);
        }

        // ONE CLOCK FOR THE WHOLE CHANGE, handed down rather than a remainder taken here: the read, the change
        // and the text made in between count against the same patience as the turn and the replacing.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using var turn = Turn(home, patience, out var waited);

        return turn is null ? waited : Rewrite(home, serviceName, change, clock, patience, heldUp);
    }

    /// <summary>The read and the write of one change, made while the change holds its turn.</summary>
    private static NotesWriting Rewrite(
        string home, string serviceName, Func<ServiceNotes, ServiceNotes> change, System.Diagnostics.Stopwatch clock, TimeSpan patience, Action? heldUp)
    {
        var current = Read(home);

        if (current.Fault is { } unread)
        {
            return new NotesWriting(null, null, unread, current.Detail);
        }

        var book = current.Book ?? NotesBook.Empty;
        var before = book.For(serviceName);
        var after = change(before);
        var text = NotesJson.Write(book.With(serviceName, after));

        if (Encoding.UTF8.GetByteCount(text) > Biggest)
        {
            return new NotesWriting(before, null, NotesFault.TooBig, PathIn(home));
        }

        return Land(PathIn(home), text, clock, patience, heldUp) is { } refused
            ? new NotesWriting(before, null, NotesFault.Unwritable, refused.Message)
            : new NotesWriting(before, after, null, string.Empty);
    }

    /// <summary>The file opened for reading, or null with what that means: nothing there, or a refusal.</summary>
    private static FileStream? Open(string path, out NotesReading unopened)
    {
        unopened = NotesReading.Nothing;

        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            unopened = Failed(NotesFault.Unreadable, refused);

            return null;
        }
    }

    /// <summary>
    /// Whether the folder is simply not there - the one failure of the folder that means no tags. Asked
    /// of its attributes, which follow nothing.
    /// </summary>
    private static bool Gone(string home)
    {
        try
        {
            _ = File.GetAttributes(home);

            return false;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return failed is FileNotFoundException or DirectoryNotFoundException;
        }
    }

    /// <summary>
    /// The refusal for a folder or a file that is not one only administrators can change. A folder whose
    /// list cannot be read is one of them: who could change it is exactly what was not seen.
    /// </summary>
    private static NotesReading Distrusted(FolderCheck check) =>
        new(null, NotesFault.NotTrusted, AccessDenied.Code, check.Path + " " + (check.Cause ?? check.Fault.ToString()));

    /// <summary>A mark at the start is allowed, because a text editor may write one.</summary>
    private static string Text(byte[] bytes)
    {
        var text = Strict.GetString(bytes);

        return text.Length > 0 && text[0] == ByteOrderMark ? text[1..] : text;
    }

    /// <summary>
    /// The users of the machine may read the file. Given to the temporary file before it is moved over
    /// the old one, because the move keeps the moved file's own list - measured 2026-12-01: a file made
    /// plain and given the entry afterwards comes out with it and the three inherited entries, while a
    /// file MADE with a list holding only this entry comes out with only this entry, SYSTEM and
    /// Administrators gone.
    /// </summary>
    private static void UsersMayRead(string file)
    {
        var info = new FileInfo(file);
        var security = info.GetAccessControl(AccessControlSections.Access);

        security.AddAccessRule(new FileSystemAccessRule(Users, FileSystemRights.Read, AccessControlType.Allow));
        info.SetAccessControl(security);
    }

    private static NotesReading Failed(NotesFault fault, Exception refused) =>
        new(null, fault, refused.HResult & 0xFFFF, refused.Message);
}
