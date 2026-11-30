using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// What the account verb was asked for, as typed - backlog 555 part (c), the owner's decisions of 2026-11-25.
/// </summary>
/// <param name="Word">The account, as written after the name. Empty when none was.</param>
/// <param name="PasswordStdin">
/// Whether the password comes from standard input rather than from a question in the terminal - the one way a script
/// hands one over without putting it on the line, where shell histories and process lists keep it.
/// </param>
/// <param name="RemoveFrom">The account named after <c>--remove-logon-right</c>, or nothing.</param>
internal sealed record AccountAsk(string Word, bool PasswordStdin, string? RemoveFrom)
{
    /// <summary>Nothing asked - every verb but one.</summary>
    internal static AccountAsk None { get; } = new(string.Empty, PasswordStdin: false, RemoveFrom: null);
}

/// <summary>
/// The account verb's word and its two switches, read as they go past - a small collector of its own beside
/// <see cref="RecoverySwitches"/>, for the reason that one gives: <c>CommandLine.Read</c> is the longest method in the
/// product, and one line there hands each argument here.
/// </summary>
internal sealed class AccountSwitches
{
    internal const string PasswordStdin = "--password-stdin";
    internal const string RemoveLogonRight = "--remove-logon-right";

    private string _word = string.Empty;
    private bool _took;
    private bool _stdin;
    private string? _remove;

    /// <summary>
    /// Takes the bare word after the name as the account, on the one verb that has one. False for any other word, and
    /// for a second one, which the reader then counts as a word too many - an empty first one included, which stays
    /// empty so the refusal says the account is missing.
    /// </summary>
    internal bool TakeWord(CommandKind kind, string argument)
    {
        if (kind != CommandKind.SetAccount || _took)
        {
            return false;
        }

        (_word, _took) = (argument, true);

        return true;
    }

    /// <summary>
    /// Takes one of the two switches - the account to take the right back from after it or after an <c>=</c>, the way
    /// <c>--query</c> takes one. False for any other argument. An empty account is a value missing, never an account.
    /// </summary>
    internal bool Take(string[] arguments, ref int index, List<string> given, List<string> incomplete)
    {
        var argument = arguments[index];

        if (Arguments.Matches(argument, PasswordStdin))
        {
            _stdin = true;
            given.Add(PasswordStdin);

            return true;
        }

        string? value;

        if (argument.StartsWith(RemoveLogonRight + "=", StringComparison.OrdinalIgnoreCase))
        {
            value = argument[(RemoveLogonRight.Length + 1)..];
        }
        else if (Arguments.Matches(argument, RemoveLogonRight))
        {
            value = Arguments.NeedsValue(arguments, index) ? null : arguments[++index];
        }
        else
        {
            return false;
        }

        given.Add(RemoveLogonRight);

        if (string.IsNullOrWhiteSpace(value))
        {
            incomplete.Add(RemoveLogonRight);
        }
        else
        {
            _remove = value;
        }

        return true;
    }

    internal AccountAsk Ask() => new(_word, _stdin, _remove);
}

/// <summary>Turns the account verb's words into the change the core plans - nothing for every other verb.</summary>
internal static class AccountAsks
{
    internal static AccountChange? Change(CommandLine options) => options.Kind == CommandKind.SetAccount
        ? new AccountChange(options.Account.Word, options.Restart, options.Account.RemoveFrom)
        : null;
}