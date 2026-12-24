using System.Buffers.Text;
using System.Text;
using Bws.Core.Assistants;
using Bws.Core.Planning;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// What an assistant asked for, on its way to the window as one argument. Any program of this person can start the
/// window with any argument, so whatever is not exactly what this program writes has to come back as nothing.
/// </summary>
public sealed class AssistantProposalTests
{
    private const string Id = "0123456789abcdef0123456789abcdef";

    [Fact]
    [Trait("search", "weekly")]
    public void Whatever_is_asked_arrives_as_it_was_asked() => Asks.Searched(
        action =>
        {
            var sent = AssistantProposal.Of(action);
            var arrived = AssistantProposal.Read(["--other", AssistantProposal.Argument, sent.Encode()!]).Proposed;

            return arrived is not null && arrived.Id == sent.Id && Same(arrived.Action, action);
        },
        new(4_000) { Print = action => AssistantProposal.Of(action).Encode() ?? "too long" });

    /// <summary>A damaged one is refused or is a proposal like any other. It never throws and never half arrives.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_damaged_one_is_refused_or_still_holds_together() => Gen.Select(Asks, Gen.Int[0, 100_000], Gen.Int[0, 40], Gen.Int[0, Damage.Kinds - 1], Gen.Bool)
        .Searched(
            drawn =>
            {
                var (action, at, length, kind, inside) = drawn;
                var text = AssistantProposal.Of(action).Encode()!;

                // Half of the time in the argument itself, half of the time in the document inside it.
                var whole = inside ? Encoding.UTF8.GetString(Base64Url.DecodeFromChars(text)) : text;
                var damaged = new Damage(at % whole.Length, length, kind).To(whole, inside ? '}' : 'A');
                var read = AssistantProposal.Parse(inside ? Base64Url.EncodeToString(Encoding.UTF8.GetBytes(damaged)) : damaged);

                return read is null || AssistantProposal.Fits(read.Action);
            },
            new(6_000));

    /// <summary>One value swapped for an odd one: a number where a name belongs, a list of nothing, half of a character.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void One_with_an_odd_value_inside_is_refused_or_still_holds_together() => Gen.OneOf([.. Whole.Select(Damaged.Swapped)]).Searched(
        text => AssistantProposal.Parse(Base64Url.EncodeToString(Encoding.UTF8.GetBytes(text))) is not { } read || AssistantProposal.Fits(read.Action),
        new(6_000) { Print = text => text });

    [Theory]
    [InlineData("")]
    [InlineData("not base64 at all!")]
    [InlineData("AAAA")]
    public void Text_that_is_not_one_is_refused(string text) => Assert.Null(AssistantProposal.Parse(text));

    /// <summary>Each differs from a good one in the one thing its line shows.</summary>
    [Theory]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":["Fax"]}""", true)]
    [InlineData("""{"V":2,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789ABCDEF0123456789ABCDEF","Do":"Stop","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"..\\..\\x","Do":"Stop","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Do":"Stop","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"stop","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"0","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":[]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":[null]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":[""]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":["a\u202eb"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":["Fax"],"More":1}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Do":"Start","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Stop","Names":["Fax"],"To":"Disabled"}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"Start","Names":["Fax"],"Deps":true}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetStartType","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetStartType","Names":["Fax"],"To":"Manual","Stop":true}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetRecovery","Names":["Fax"]}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetRecovery","Names":["Fax"],"Recovery":{"Parts":["Command"],"Items":[],"Command":"x.exe"}}""", true)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetRecovery","Names":["Fax"],"Recovery":{"Parts":["Command"],"Items":[],"Command":"x\u202etxt.exe"}}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetRecovery","Names":["Fax"],"Recovery":{"Parts":["None"],"Items":[]}}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetRecovery","Names":["Fax"],"Recovery":{"Parts":["Actions"],"Items":[null]}}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetRecovery","Names":["Fax"],"Recovery":{"Parts":["Actions"],"Items":[{"Do":"RestartService","Ms":-1}]}}""", false)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetAccount","Names":["Fax"],"Account":{"Name":"LocalService"}}""", true)]
    [InlineData("""{"V":1,"Id":"0123456789abcdef0123456789abcdef","Do":"SetAccount","Names":["Fax"],"Account":{"Name":"LocalService","Password":"x"}}""", false)]
    public void Every_part_has_to_be_one_this_program_writes(string text, bool good) =>
        Assert.Equal(good, AssistantProposal.Parse(Base64Url.EncodeToString(Encoding.UTF8.GetBytes(text))) is not null);

    [Fact]
    public void One_that_could_not_be_read_is_told_from_none_at_all()
    {
        Assert.Equal((null, false), AssistantProposal.Read(["--catalogue"]));
        Assert.Equal((null, true), AssistantProposal.Read([AssistantProposal.Argument]));
        Assert.Equal((null, true), AssistantProposal.Read([AssistantProposal.Argument, "x"]));
    }

    [Fact]
    public void One_that_would_not_fit_on_a_command_line_is_not_written()
    {
        var names = Enumerable.Range(0, AssistantProposal.MostServices).Select(number => new string('n', 200) + number).ToArray();

        Assert.True(AssistantProposal.Fits(new BulkAction(ActionKind.Stop, names)));
        Assert.Null(AssistantProposal.Of(new BulkAction(ActionKind.Stop, names)).Encode());
        Assert.False(AssistantProposal.Fits(new BulkAction(ActionKind.Stop, [.. names, "one more"])));
    }

    /// <summary>
    /// The sheet for these asks for one name to be typed or has one account form, so a proposal naming more could only
    /// be shown in part - and what the person sees has to be all that was asked.
    /// </summary>
    [Fact]
    public void A_change_the_window_shows_for_one_service_names_one()
    {
        var ones = Enum.GetValues<ActionKind>().Where(AssistantProposal.TakesOne).ToArray();

        Assert.Equal([ActionKind.ForceStop, ActionKind.ForceRestart, ActionKind.SetAccount], ones);
        Assert.All(ones, kind =>
        {
            var account = kind == ActionKind.SetAccount ? new AccountChange("LocalService", false, null) : null;

            Assert.True(AssistantProposal.Fits(new BulkAction(kind, ["Fax"], Account: account)));
            Assert.False(AssistantProposal.Fits(new BulkAction(kind, ["Fax", "Spooler"], Account: account)));
        });
        Assert.True(AssistantProposal.Fits(new BulkAction(ActionKind.Stop, ["Fax", "Spooler"])));
    }

    private static readonly string[] Whole =
    [
        $$"""{"V":1,"Id":"{{Id}}","Do":"Stop","Names":["Fax","Spooler"],"Deps":true}""",
        $$"""{"V":1,"Id":"{{Id}}","Do":"SetStartType","Names":["Fax"],"To":"Disabled","Stop":true}""",
        $$$"""{"V":1,"Id":"{{{Id}}}","Do":"SetRecovery","Names":["Fax"],"Recovery":{"Parts":["Actions","Command"],"Items":[{"Do":"RunProgram","Ms":1000}],"Reset":-1,"Command":"x.exe","Message":"m","Errors":true}}""",
        $$$"""{"V":1,"Id":"{{{Id}}}","Do":"SetAccount","Names":["Fax"],"Account":{"Name":".\\Backup","Restart":true,"Remove":".\\Old"}}"""
    ];

    private static bool Same(BulkAction one, BulkAction other) =>
        one.Kind == other.Kind
        && one.ServiceNames.SequenceEqual(other.ServiceNames, StringComparer.Ordinal)
        && (one.IncludeDependents, one.To, one.AlsoStop, one.Account) == (other.IncludeDependents, other.To, other.AlsoStop, other.Account)
        && one.Recovery?.Parts == other.Recovery?.Parts
        && one.Recovery?.To.OnNonCrashFailures == other.Recovery?.To.OnNonCrashFailures
        && Same(one.Recovery?.To.List, other.Recovery?.To.List);

    private static bool Same(RecoveryList? one, RecoveryList? other) =>
        one is null || other is null
            ? one == other
            : one.Items.SequenceEqual(other.Items)
                && (one.ResetPeriod, one.Command, one.RebootMessage) == (other.ResetPeriod, other.Command, other.RebootMessage);

    private static readonly Gen<string> Word = Gen.Char["abcXYZ019 .-_$@(){}\"'%&\\/;,<>" + "\u0105\u4e2d"].Array[1, 12].Select(letters => new string(letters));

    private static readonly Gen<RecoveryChange> Recoveries = Gen.Select(
        Gen.Int[1, 15],
        Gen.Select(Gen.OneOf(Enum.GetValues<RecoveryAction>()), Gen.Int[0, 5_000_000], (action, delay) => new RecoveryItem(action, TimeSpan.FromMilliseconds(delay))).List[0, 4],
        Gen.Int[-1, 9_000_000],
        Word.Null(),
        Word.Null(),
        Gen.Bool,
        (parts, items, reset, command, message, errors) => new RecoveryChange(
            (RecoveryParts)parts,
            new RecoverySettings(
                new RecoveryList(items, reset < 0 ? Timeout.InfiniteTimeSpan : TimeSpan.FromSeconds(reset)) { Command = command, RebootMessage = message },
                errors)));

    /// <summary>Asks that hold together, of every kind there is.</summary>
    private static readonly Gen<BulkAction> Asks = Gen.Select(
        Gen.OneOf(Enum.GetValues<ActionKind>()),
        Word.Array[1, 6],
        Gen.Bool,
        Gen.OneOf(Enum.GetValues<StartSetting>()),
        Recoveries,
        Gen.Select(Word, Gen.Bool, Word.Null(), (name, restart, remove) => new AccountChange(name, restart, remove)),
        (kind, names, yes, to, recovery, account) => new BulkAction(
            kind,
            AssistantProposal.TakesOne(kind) ? names[..1] : names,
            IncludeDependents: yes && (kind is ActionKind.Stop or ActionKind.Restart or ActionKind.ForceStop or ActionKind.ForceRestart
                || (kind == ActionKind.SetAccount && account.Restart)),
            To: kind == ActionKind.SetStartType ? to : null,
            AlsoStop: yes && kind == ActionKind.SetStartType && to == StartSetting.Disabled,
            Recovery: kind == ActionKind.SetRecovery ? recovery : null,
            Account: kind == ActionKind.SetAccount ? account : null));
}
