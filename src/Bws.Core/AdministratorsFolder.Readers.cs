using System.Security.AccessControl;
using System.Security.Principal;

namespace Bws.Core;

/// <summary>
/// What lets a reader without elevation judge the administrators' folder - owner's decisions D6 and D7
/// of 2026-12-01 and 2026-12-02. The tags and notes file lives in it and is read by every account, and a
/// file is trusted only once the folder passed, which a reader can judge only when it may read the
/// folder's own list. A file of its own because the class stood near the length ceiling.
/// </summary>
public static partial class AdministratorsFolder
{
    private static readonly SecurityIdentifier Users = new(WellKnownSidType.BuiltinUsersSid, null);

    /// <summary>The users of the machine may read the folder's own list, and nothing else, and nothing below.</summary>
    private static FileSystemAccessRule UsersReadTheList() =>
        new(Users, FileSystemRights.ReadPermissions, InheritanceFlags.None, PropagationFlags.None, AccessControlType.Allow);

    /// <summary>
    /// Gives a folder made before <see cref="Closed"/> carried <see cref="UsersReadTheList"/> that entry,
    /// when it does not have it - called by <see cref="Prepare"/> once the folder passed, and by every
    /// change of the tags and notes file, both elevated. Reading is all the entry gives, so it cannot
    /// make the folder fail the rule.
    /// </summary>
    public static void LetUsersReadTheList(string home)
    {
        var folder = new DirectoryInfo(home);
        var security = folder.GetAccessControl(AccessControlSections.Access);
        var already = security.GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier))
            .OfType<FileSystemAccessRule>()
            .Any(rule => rule.AccessControlType == AccessControlType.Allow
                && Users.Equals(rule.IdentityReference)
                && rule.FileSystemRights.HasFlag(FileSystemRights.ReadPermissions));

        if (!already)
        {
            security.AddAccessRule(UsersReadTheList());
            folder.SetAccessControl(security);
        }
    }

    /// <summary>
    /// Gives a folder that passed, made before <see cref="Closed"/> carried <see cref="UsersReadTheList"/>,
    /// that entry - owner's decision D7. Without it a reader without elevation cannot judge the folder, so
    /// the tags and notes stay unread for them however many there are.
    ///
    /// <b>A failure here is not a failure of the folder</b>: it passed and it is ours, and the window must
    /// not refuse to start over an entry that only helps somebody else read. A reader who still cannot
    /// judge the folder says so on every entry, and a change of the tags asks for the entry again and
    /// refuses when it cannot give it (NotesFile.Change).
    /// </summary>
    private static void Heal(string home)
    {
        try
        {
            LetUsersReadTheList(home);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Nothing to say here, by the argument above - the readers say it.
        }
    }
}
