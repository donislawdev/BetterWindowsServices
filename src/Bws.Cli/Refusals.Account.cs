namespace Bws.Cli;

/// <summary>
/// What is wrong with an account ask, before the manager is opened - since 2026-11-30, backlog 555 part (c). A file of its
/// own because the class stood near the length ceiling.
/// </summary>
internal static partial class Refusals
{
    /// <summary>
    /// What is wrong with an account ask, or nothing: no account, or <c>--dependents</c> without the restart it is
    /// about - the restart is the only part of this verb that moves anything, so the word would do nothing without it.
    /// </summary>
    private static int? AboutTheAccount(CommandLine options)
    {
        if (options.Account.Word.Length == 0)
        {
            Console.Error.WriteLine(Texts.Of("cli.missingAccount", Examples.For("cli.missingAccount", options.ServiceName)));

            return ExitCode.Usage;
        }

        if (options.Dependents && !options.Restart)
        {
            Console.Error.WriteLine(Texts.Of("cli.dependentsNeedRestart", Examples.For("cli.dependentsNeedRestart", options.ServiceName)));

            return ExitCode.Usage;
        }

        return null;
    }
}
