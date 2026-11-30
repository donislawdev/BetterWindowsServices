using Bws.Core.Planning;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>bws account</c> - spec C6, backlog 555 part (c), the owner's decisions of 2026-11-25: the words read, what is
/// refused before the manager is opened, the line the core writes read back as the same ask, the password read from
/// standard input and from keys, and the sentences its plans carry.
/// </summary>
public sealed class AccountCommandTests
{
    [Fact]
    public void The_verb_reads_a_name_an_account_and_its_switches()
    {
        var read = CommandLine.Read(
            ["account", "Spooler", @".\BwsLabAcct", "--password-stdin", "--restart", "--dependents", "--remove-logon-right=CONTOSO\\old", "--dry-run"]);

        Assert.True(read.NothingWrong);
        Assert.Equal(ActionKind.SetAccount, WriteCommands.AskedFor(read.Kind));
        Assert.Equal(new AccountChange(@".\BwsLabAcct", Restart: true, RemoveLogonRightFrom: @"CONTOSO\old"), AccountAsks.Change(read));
        Assert.True(read.Account.PasswordStdin);
        Assert.Null(Refusals.Answer(read));
    }

    [Fact]
    public void No_account_and_dependants_without_a_restart_are_refused_before_anything_is_read()
    {
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(["account", "Spooler"])));
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(["account", "Spooler", "LocalService", "--dependents"])));
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(["account", "Spooler", "LocalService", "--remove-logon-right", ""])));
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(["account", "Spooler", "LocalService", "--force"])));
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(["account", "Spooler", "LocalService", "NetworkService"])));
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(["account", "Spooler", "", "LocalService"])));
    }

    /// <summary>
    /// The account line - for an ask and for a way back alike, one renderer - read back by this tool as the same ask,
    /// cut the way PowerShell cuts it, with a name that begins with a dash so the words after <c>--</c> are checked too.
    /// </summary>
    [Theory]
    [InlineData("Spooler")]
    [InlineData("-leading $and space")]
    public void The_account_line_the_core_writes_is_the_account_this_tool_reads_back(string name)
    {
        AccountChange[] changes =
        [
            new(@"NT AUTHORITY\Local Service"),
            new(@".\Bws Lab", Restart: true),
            new("LocalSystem", RemoveLogonRightFrom: @"CONTOSO\o'brien$")
        ];

        foreach (var change in changes)
        {
            // The ask restarts with what depends on the entry when it says to, and a way back never restarts anything.
            foreach (var (line, restarts) in new[]
            {
                (EquivalentCommand.For(new ServiceAction(ActionKind.SetAccount, name, IncludeDependents: change.Restart, Account: change)), change.Restart),
                (EquivalentCommand.For(new ReversalStep(name, StepOperation.SetAccount, Account: change with { Restart = false })), false)
            })
            {
                var read = CommandLine.Read([.. new PowerShellWords().Of(line).Skip(1)]);

                Assert.True(read.Kind == CommandKind.SetAccount && read.ServiceName == name, $"'{line}' read as {read.Kind} {read.ServiceName}.");
                Assert.True(read.NothingWrong && Refusals.Answer(read) is null, $"'{line}' left something this tool refuses.");
                Assert.Equal(change.Account, read.Account.Word);
                Assert.Equal(change.RemoveLogonRightFrom, read.Account.RemoveFrom);
                Assert.Equal((restarts, restarts), (read.Restart, read.Dependents));
            }
        }
    }

    [Theory]
    [InlineData("s3cret\n", "s3cret")]
    [InlineData("s3cret\r\nnext line", "s3cret")]
    [InlineData("with space and ; tail", "with space and ; tail")]
    public void Standard_input_gives_its_first_line_without_the_line_ending(string input, string expected)
    {
        using var password = AccountPasswords.Line(new StringReader(input));

        Assert.True(password!.Holds(expected));
    }

    [Fact]
    public void Standard_input_with_nothing_or_too_much_gives_no_password()
    {
        Assert.Null(AccountPasswords.Line(new StringReader(string.Empty)));
        Assert.Null(AccountPasswords.Line(new StringReader("\r\n")));
        Assert.Null(AccountPasswords.Line(new StringReader(new string('x', AccountPasswords.Longest + 1))));
    }

    [Fact]
    public void Keys_give_what_was_typed_with_backspace_taken_back_and_escape_giving_up()
    {
        using var typed = AccountPasswords.Typed(Keys("ab", Key(ConsoleKey.Backspace), "c", Key(ConsoleKey.Enter)), out var tooLong);

        Assert.True(typed!.Holds("ac") && !tooLong);
        Assert.Null(AccountPasswords.Typed(Keys("ab", Key(ConsoleKey.Escape)), out tooLong));
        Assert.False(tooLong);
        Assert.Null(AccountPasswords.Typed(Keys("ab", new ConsoleKeyInfo('\u0003', ConsoleKey.C, false, false, true)), out tooLong));
        Assert.False(tooLong);
    }

    /// <summary>
    /// A paste longer than any password is refused, never tried cut short - a wrong password counts towards the
    /// account's lockout. Backspace after the overflow does not make it whole again: the characters past the buffer were
    /// never kept. Exactly the longest is still a password, the canary that the ceiling is where it says.
    /// </summary>
    [Fact]
    public void A_typed_password_longer_than_any_is_refused_rather_than_cut_short()
    {
        var longest = new string('x', AccountPasswords.Longest);

        using var fits = AccountPasswords.Typed(Keys(longest, Key(ConsoleKey.Enter)), out var tooLong);

        Assert.True(fits!.Holds(longest) && !tooLong);
        Assert.Null(AccountPasswords.Typed(Keys(longest + "yz", Key(ConsoleKey.Enter)), out tooLong));
        Assert.True(tooLong);
        Assert.Null(AccountPasswords.Typed(Keys(longest + "y", Key(ConsoleKey.Backspace), Key(ConsoleKey.Backspace), Key(ConsoleKey.Enter)), out tooLong));
        Assert.True(tooLong);
    }

    [Fact]
    public void Only_a_plan_that_tries_a_password_asks_for_one()
    {
        var account = new ServiceAccount(@".\BwsLabAcct", "S-1-5-21-1-2-3-1001", AccountKind.User);
        var trying = Plan(new PlanStep("Spooler", "Spooler", StepOperation.CheckPassword, StepReason.Requested, Account: new AccountStep(account)));
        var writing = Plan(new PlanStep("Spooler", "Spooler", StepOperation.SetAccount, StepReason.Requested,
            Account: new AccountStep(account with { Name = "LocalSystem", Kind = AccountKind.LocalSystem })));

        Assert.True(AccountPasswords.Needed(trying));
        Assert.False(AccountPasswords.Needed(writing));
        Assert.Null(AccountPasswords.For(writing, AccountAsk.None, out var ended));
        Assert.Null(ended);
    }

    [Fact]
    public void The_steps_say_which_account_they_are_about()
    {
        var account = new ServiceAccount(@".\BwsLabAcct", "S-1-5-21-1-2-3-1001", AccountKind.User);
        var rendered = PlanText.Render(Plan(
            new PlanStep("Spooler", "Spooler", StepOperation.CheckPassword, StepReason.Requested, Account: new AccountStep(account)),
            new PlanStep("Spooler", "Spooler", StepOperation.GrantLogonRight, StepReason.Requested, Account: new AccountStep(account)),
            new PlanStep("Spooler", "Spooler", StepOperation.SetAccount, StepReason.Requested, Account: new AccountStep(account, "LocalSystem"))));

        Assert.Contains(@"try the password of .\BwsLabAcct", rendered, StringComparison.Ordinal);
        Assert.Contains(@"allow .\BwsLabAcct to log on as a service", rendered, StringComparison.Ordinal);
        Assert.Contains(@"run as .\BwsLabAcct", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void A_right_kept_names_the_account_and_who_needs_it_in_the_singular_and_the_plural()
    {
        Assert.Equal(
            @".\BwsLabAcct keeps the right to log on as a service, because Other is set to run as it.",
            PlanText.Describe(new PlanWarning(PlanWarningKind.LogonRightKept, "Spooler", [@".\BwsLabAcct", "Other"])));

        Assert.Equal(
            @".\BwsLabAcct keeps the right to log on as a service, because these are set to run as it: A, B.",
            PlanText.Describe(new PlanWarning(PlanWarningKind.LogonRightKept, "Spooler", [@".\BwsLabAcct", "A", "B"])));
    }

    [Fact]
    public void A_bare_name_is_refused_with_the_spelling_that_works()
    {
        Assert.Equal(
            @"BwsLabAcct does not say where the account is. Write .\BwsLabAcct for an account of this computer, or DOMAIN\BwsLabAcct for one of a domain. Nothing was changed.",
            PlanText.Describe(new PlanProblem(PlanProblemKind.AccountWithoutDomain, "Spooler", ["BwsLabAcct"])));
    }

    private static OperationPlan Plan(params PlanStep[] steps) => new()
    {
        Action = new ServiceAction(ActionKind.SetAccount, "Spooler", Account: new AccountChange(@".\BwsLabAcct")),
        Steps = steps,
        Warnings = [],
        Problems = []
    };

    private static ConsoleKeyInfo Key(ConsoleKey key) => new('\0', key, false, false, false);

    private static Func<ConsoleKeyInfo> Keys(params object[] script)
    {
        var keys = new Queue<ConsoleKeyInfo>(script.SelectMany(one => one is string text
            ? text.Select(character => new ConsoleKeyInfo(character, ConsoleKey.A, false, false, false))
            : [(ConsoleKeyInfo)one]));

        return keys.Dequeue;
    }
}
