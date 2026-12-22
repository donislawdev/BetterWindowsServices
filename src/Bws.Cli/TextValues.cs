namespace Bws.Cli;

/// <summary>The free text a command line carried, in the switches that take some.</summary>
/// <param name="Note">The snapshot's note. Null when none was given, which is not the same as an empty one.</param>
/// <param name="Expect">What a check expects, as typed. Null when none was given.</param>
/// <param name="Saved">The name of a saved search, as typed. Null when none was given.</param>
internal sealed record TextValues(string? Note, string? Expect, string? Saved)
{
    /// <summary>Nothing given.</summary>
    internal static TextValues None { get; } = new(Note: null, Expect: null, Saved: null);
}
