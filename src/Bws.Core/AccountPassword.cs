namespace Bws.Core;

/// <summary>
/// The password of an account a service is set to run as, held for the length of one run - backlog 555 part (c), the
/// owner's decisions of 2026-11-25.
///
/// <b>Characters in memory that does not move, wiped when it is let go, and never a string.</b> A string cannot be
/// wiped and the runtime may copy it anywhere, so a password that once became one is somewhere in the process until the
/// process ends. This array sits on the pinned heap - the collector never copies it - and is zeroed by
/// <see cref="Dispose"/>, which every holder calls in a <c>using</c>.
///
/// <b>Handed to the run beside the plan, never inside it</b>, so no plan, document, way back or log can carry it.
/// </summary>
public sealed class AccountPassword : IDisposable
{
    /// <summary>The characters, then a terminating zero - what both Windows calls that take it read.</summary>
    private readonly char[] _characters;

    private bool _gone;

    private AccountPassword(ReadOnlySpan<char> characters)
    {
        _characters = GC.AllocateArray<char>(characters.Length + 1, pinned: true);
        characters.CopyTo(_characters);
        Length = characters.Length;
    }

    /// <summary>How many characters it holds.</summary>
    public int Length { get; }

    /// <summary>
    /// A copy of these characters. The caller wipes its own buffer - this cannot reach it.
    /// </summary>
    public static AccountPassword From(ReadOnlySpan<char> characters) => new(characters);

    /// <summary>
    /// The characters with their terminating zero, for the call that hands them to Windows - pinned already, so a
    /// <c>fixed</c> over this costs nothing and copies nothing.
    /// </summary>
    internal ReadOnlySpan<char> Terminated
    {
        get
        {
            ObjectDisposedException.ThrowIf(_gone, this);

            return _characters;
        }
    }

    /// <summary>
    /// Whether these are exactly the characters given - compared in place, so asking never makes a string of either.
    /// For the tests of the two places that build one from what somebody typed.
    /// </summary>
    public bool Holds(ReadOnlySpan<char> expected) => Terminated[..^1].SequenceEqual(expected);

    /// <summary>Whether every character is zero - for the test that holds the one promise this class makes.</summary>
    internal bool IsWiped => Array.TrueForAll(_characters, character => character == '\0');

    /// <summary>Wipes the characters. A second call does nothing.</summary>
    public void Dispose()
    {
        if (_gone)
        {
            return;
        }

        Array.Clear(_characters);
        _gone = true;
    }
}
