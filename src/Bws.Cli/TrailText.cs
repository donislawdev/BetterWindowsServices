using System.Text;
using Bws.Core.History;

namespace Bws.Cli;

/// <summary>
/// What the System log recorded about a change, by whom and when, beside the change itself - and what it
/// could not say, after the last of them. See <see cref="ChangeTrail"/> for the two changes it can speak
/// about, and for why the recorded change is printed whole.
/// </summary>
internal static class TrailText
{
    /// <summary>The line under a changed field, or none when the log holds nothing for it.</summary>
    internal static void Changed(StringBuilder text, ServiceChange? change)
    {
        if (change is not null)
        {
            text.AppendLine(Texts.Of(
                "cli.diff.changedBy",
                HistoryText.When(change.At),
                HistoryText.Who(change.By),
                HistoryText.Word(change.Words.StartTypeBefore),
                HistoryText.Word(change.Words.StartTypeAfter)));
        }
    }

    /// <summary>The line under an entry that was not there before, or none when no installation was tied to it.</summary>
    internal static void Installed(StringBuilder text, ServiceChange? change)
    {
        if (change is not null)
        {
            text.AppendLine(Texts.Of("cli.diff.installed", HistoryText.When(change.At), HistoryText.Who(change.By)));
        }
    }

    /// <summary>
    /// What stayed without an author and why, and a blank line after it. <b>Every one of them is named</b>,
    /// because a change with no line under it reads as one nobody looked up.
    /// </summary>
    internal static void Admissions(StringBuilder text, ChangeTrail trail)
    {
        List<string> said = [];

        if (trail.TiesInstallations)
        {
            said.Add(Texts.Of("cli.diff.trail.tied"));
        }

        if (trail.Failure is { } why)
        {
            said.Add(Texts.Of("cli.diff.trail.failed", why));
        }

        if (trail.BeforeTheLog.Count > 0)
        {
            var names = string.Join(", ", trail.BeforeTheLog);

            said.Add(trail.LogBegins is { } begins
                ? Texts.Of("cli.diff.trail.short", HistoryText.When(begins), names)
                : Texts.Of("cli.diff.trail.empty", names));
        }

        if (trail.NotRecorded.Count > 0)
        {
            said.Add(Texts.Of("cli.diff.trail.notRecorded", string.Join(", ", trail.NotRecorded)));
        }

        if (trail.NotTied.Count > 0)
        {
            said.Add(Texts.Of("cli.diff.trail.notTied", string.Join(", ", trail.NotTied)));
        }

        foreach (var line in said)
        {
            text.AppendLine(line);
        }

        if (said.Count > 0)
        {
            text.AppendLine();
        }
    }
}
