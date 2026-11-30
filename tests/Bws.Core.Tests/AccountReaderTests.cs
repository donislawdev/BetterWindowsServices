using System.Security.Principal;
using Bws.Core.Planning;

namespace Bws.Core.Tests;

/// <summary>
/// The account questions and writes asked of the real machine - only where nothing can change: names looked up,
/// rights and accounts read, and every write sent to a service or an account that does not exist, so Windows refuses
/// it. Since 2026-11-30 (backlog 555 part c). What a write does on a machine is measured on the throwaway one
/// (tools/vm-service/account-probe.ps1 -Product), never here.
///
/// <b>Every answer here has two right shapes on purpose</b> where the machine decides - with and without
/// administrator rights - and each test says which it got rather than skipping the other.
/// </summary>
public sealed class AccountReaderTests
{
    private const string NoSuchEntry = "BwsNoSuchEntry-555c";

    private static readonly WindowsAccountReader Reader = new();

    [Fact]
    public void A_built_in_group_and_the_account_running_the_tests_are_found_with_what_they_are()
    {
        // Named the way THIS machine names it - BUILTIN\Administratorzy on the owner's, and English nowhere promised.
        var named = new SecurityIdentifier("S-1-5-32-544").Translate(typeof(NTAccount)).Value;
        var administrators = Reader.Find(named);

        Assert.True(administrators.IsPresent, administrators.Reason);
        Assert.Equal("S-1-5-32-544", administrators.Value!.Sid);
        Assert.Null(AccountSpelling.KindOf(administrators.Value, Environment.MachineName));

        using var identity = WindowsIdentity.GetCurrent();
        var me = Reader.Find(identity.Name);

        Assert.True(me.IsPresent, me.Reason);
        Assert.Equal(identity.User!.Value, me.Value!.Sid);
    }

    [Fact]
    public void A_name_nobody_has_is_absent_rather_than_refused()
    {
        Assert.Equal(ReadOutcome.Absent, Reader.Find(Environment.MachineName + @"\BwsNoSuchUser555c").Outcome);
    }

    [Fact]
    public void The_rights_of_a_built_in_group_are_read_or_refused_as_they_are_without_administrator_rights()
    {
        var rights = Reader.RightsOf("S-1-5-32-544");

        Assert.True(
            rights.IsPresent || (rights.Outcome == ReadOutcome.Denied && rights.ErrorCode == AccessDenied.Code),
            $"{rights.Outcome} {rights.ErrorCode} {rights.Reason}");

        // A SID nobody gave a right holds none - an empty list, never a refusal that says something else.
        var nobody = Reader.RightsOf("S-1-5-21-1-2-3-4242");

        Assert.True(nobody.IsPresent ? nobody.Value!.Count == 0 : nobody.ErrorCode == AccessDenied.Code, $"{nobody.Outcome} {nobody.ErrorCode}");
    }

    [Fact]
    public void An_entry_every_Windows_has_is_read_with_its_account_and_one_that_is_not_there_is_refused()
    {
        var eventLog = Reader.ReadLogon("EventLog");

        Assert.True(eventLog.IsPresent, eventLog.Reason);
        Assert.False(string.IsNullOrEmpty(eventLog.Value!.Account));
        Assert.False(eventLog.Value.Interactive);

        Assert.Equal(ReadOutcome.Denied, Reader.ReadLogon(NoSuchEntry).Outcome);
    }

    [Fact]
    public void The_services_set_to_run_as_local_service_are_found_or_the_whole_answer_is_refused()
    {
        var users = Reader.SetToRunAs(AccountSpelling.LocalServiceSid);

        Assert.True(
            users.IsPresent ? users.Value!.Contains("EventLog", StringComparer.OrdinalIgnoreCase) : users.Outcome == ReadOutcome.Denied,
            $"{users.Outcome} {users.ErrorCode}");
    }

    [Fact]
    public void A_wrong_password_for_an_account_nobody_has_is_refused_and_counts_against_nobody()
    {
        using var password = AccountPassword.From("not-the-one");
        var answer = new WindowsScmControl().CheckPassword(
            new ServiceAccount(@".\BwsNoSuchUser555c", "S-1-5-21-1-2-3-4242", AccountKind.User), password);

        Assert.False(answer.Worked);
        Assert.NotEqual(0, answer.ErrorCode);
    }

    [Fact]
    public void A_write_to_an_entry_that_is_not_there_is_refused_by_the_manager_and_one_with_no_password_by_this_tool()
    {
        var control = new WindowsScmControl();
        var service = new ServiceAccount(@"NT AUTHORITY\LocalService", AccountSpelling.LocalServiceSid, AccountKind.LocalService);
        var user = new ServiceAccount(@".\BwsNoSuchUser555c", "S-1-5-21-1-2-3-4242", AccountKind.User);

        foreach (var step in new[] { new AccountStep(service), new AccountStep(service, DropsInteractive: true) })
        {
            var answer = control.ConfigureAccount(NoSuchEntry, step, password: null);

            Assert.False(answer.Worked);
            Assert.NotEqual(0, answer.ErrorCode);
        }

        // The password is missing before anything is opened - 0, not the manager's 1060.
        Assert.Equal(0, control.ConfigureAccount(NoSuchEntry, new AccountStep(user), password: null).ErrorCode);
    }

    [Fact]
    public void Taking_the_right_from_a_SID_that_never_held_one_writes_nothing_and_says_so()
    {
        // The local security authority answers a SID with no account in its policy as not found, before it would
        // write anything - and without administrator rights it refuses to open the policy at all.
        var control = new WindowsScmControl();
        var answer = control.RemoveLogonRight("S-1-5-21-1-2-3-4242");

        Assert.False(answer.Worked);
        Assert.Contains(answer.ErrorCode, new[] { 2, AccessDenied.Code });
        Assert.True(control.ReadLogonRight("S-1-5-21-1-2-3-4242") is { IsPresent: true, Value: false } or { Outcome: ReadOutcome.Denied });
    }
}
