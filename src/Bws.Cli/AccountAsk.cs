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

/// <summary>Turns the account verb's words into the change the core plans - nothing for every other verb.</summary>
internal static class AccountAsks
{
    internal static AccountChange? Change(CommandLine options) => options.Kind == CommandKind.SetAccount
        ? new AccountChange(options.Account.Word, options.Restart, options.Account.RemoveFrom)
        : null;
}