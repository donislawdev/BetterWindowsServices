using System.Security.Principal;
using Windows.Win32;
using Windows.Win32.Security.Authentication.Identity;

namespace Bws.Core.History;

/// <summary>
/// Reads the change history out of this machine's System log.
///
/// <b>Through wevtapi rather than System.Diagnostics.Eventing.Reader</b> - NativeMethods.txt carries
/// the measurement: that namespace is not in the terminal's shared framework, so it would have been a
/// new package for bws under ADR-15.
///
/// <b>Readable without administrator rights, and measured so rather than assumed:</b> under a
/// restricted token on 2026-10-15 (tools/restricted/run.ps1) the System log answered in full - the
/// same 102 events 7040 and 7045 an elevated session saw. The Security log refused, which is one of
/// the reasons event 4697 is not read here.
///
/// <b>A query handle may only be used on the thread that made it</b> (the documentation of EvtQuery),
/// so one <see cref="Read"/> runs start to finish on whatever thread called it. The window, when it
/// reads this, has to call it from one background thread and not hop.
///
/// <b>Every failure to read is code 1, said with the number Windows gave</b>, the way a refused
/// service manager is in <see cref="WindowsScmCatalog"/>: a history that could not be read is not an
/// empty history, and printing nothing would say there were no changes.
/// </summary>
public sealed class WindowsChangeHistoryReader : IChangeHistoryReader
{
    private const string Channel = "System";

    /// <summary>
    /// Both events, from the service manager only - the query names the provider as well as the
    /// numbers, because event numbers belong to providers and another one may reuse 7040.
    /// </summary>
    private const string Changes =
        "*[System[Provider[@Name='Service Control Manager'] and (EventID=7040 or EventID=7045)]]";

    public ChangeHistory Read()
    {
        var log = new EventChannel(Channel);
        var facts = log.Facts();

        // The oldest record says how far back the log reaches, and - when it is the event Windows
        // writes after emptying a log - who emptied it.
        var oldest = log.Rendered("*", newestFirst: false, limit: 1, xml => xml);

        // EACH EVENT PARSED AS IT IS RENDERED, since 2026-10-27 - logic report C02, owner's decision "parse
        // on the fly". Until then every event was kept as its XML in one list and parsed afterwards, so a
        // large log held all of its text and all of its changes at once. The range and the absence of a
        // limit are unchanged, by the same decision: only the text goes once it has been read.
        var changes = log.Rendered(Changes, newestFirst: true, limit: int.MaxValue, xml => ChangeEvents.Change(xml)
            ?? throw new InvalidDataException(
                "The System log answered a query for events 7040 and 7045 with an event that is neither."));

        var cleared = oldest.Count == 0 ? null : ChangeEvents.ClearingOf(oldest[0], Channel);
        var reach = oldest.Count == 0 ? null : ChangeEvents.TimeOf(oldest[0]);

        var names = AccountNames.Of(
            changes.Select(change => change.By?.Sid).Append(cleared?.By?.Sid), LocalDomain());

        return new ChangeHistory(
            ChangeHistory.Cover(Channel, facts, reach, cleared is null ? null : cleared with { By = Named(cleared.By, names) }),
            [.. changes.Select(change => change with { By = Named(change.By, names) })]);
    }

    private static Actor? Named(Actor? by, IReadOnlyDictionary<string, string> names) =>
        by is null ? null : by with { Name = names.GetValueOrDefault(by.Sid) };

    /// <summary>
    /// The SID of this machine's own account domain, from the local security authority - or null
    /// when it would not say, and then only the accounts that belong to no domain get a name. Nothing
    /// is hidden by that: a SID without a name is printed as itself.
    /// </summary>
    private static unsafe SecurityIdentifier? LocalDomain()
    {
        var attributes = default(LSA_OBJECT_ATTRIBUTES);

        // Zero is STATUS_SUCCESS. The handle is owned before the answer is looked at, so a refusal
        // that still handed one back cannot leave it open.
        var opened = PInvoke.LsaOpenPolicy(null, in attributes, PInvoke.POLICY_VIEW_LOCAL_INFORMATION, out var policy);

        using (policy)
        {
            if (opened.Value != 0
                || PInvoke.LsaQueryInformationPolicy(policy, POLICY_INFORMATION_CLASS.PolicyAccountDomainInformation, out var buffer).Value != 0)
            {
                return null;
            }

            try
            {
                var domain = ((POLICY_ACCOUNT_DOMAIN_INFO*)buffer)->DomainSid;

                return domain.Value is null ? null : new SecurityIdentifier((nint)domain.Value);
            }
            finally
            {
                // Handing the memory back. A failure to free has nothing a caller could act on, and
                // turning it into an answer would replace the domain with a complaint about tidying.
                _ = PInvoke.LsaFreeMemory(buffer);
            }
        }
    }
}
