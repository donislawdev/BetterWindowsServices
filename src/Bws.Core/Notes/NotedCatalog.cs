namespace Bws.Core.Notes;

/// <summary>
/// A catalog whose listing comes back with the tags and notes of this machine already in every entry -
/// <see cref="NotesPass"/> run on whatever the inner catalog lists, with the file read again each time.
///
/// <b>Why a wrapper rather than a line where the window lists entries.</b> The window's reader takes its
/// catalog from outside so that its tests can hand it a fake one, and it stands at the ceiling for how
/// many things it is handed. Wrapping the real catalog where the window is put together keeps those tests
/// off this machine's file, and gives the window the same answer to <c>tag:</c> the command line gives.
/// </summary>
public sealed class NotedCatalog(IScmCatalog inner, Func<NotesReading> notes) : IScmCatalog
{
    public IReadOnlyList<ScmEntry> ReadAll() => NotesPass.Fill(inner.ReadAll(), notes());

    public IReadOnlyList<ScmStatus> ReadStatuses() => inner.ReadStatuses();

    public Reading<IReadOnlyList<string>> ReadDependents(string serviceName) => inner.ReadDependents(serviceName);

    public IReadOnlyList<string> ReadHeld(IReadOnlyList<string> names) => inner.ReadHeld(names);
}
