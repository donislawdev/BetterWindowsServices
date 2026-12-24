using System.Text.Json.Nodes;

namespace Bws.Cli.Mcp;

/// <summary>
/// Takes out of an answer what tells who and where this computer is and no question needs: the name of the computer and
/// the path of the person's own folder. Accounts and other paths stay, since most questions about services are about
/// them (owner's decision, 2026-12-24).
/// </summary>
/// <param name="home">The person's own folder.</param>
/// <param name="computer">The name of this computer.</param>
internal sealed class AssistantVeil(string home, string computer)
{
    private const string Home = "~";

    /// <summary>The same answer, with both left out of every text in it.</summary>
    internal JsonNode? Over(JsonNode? node)
    {
        if (node is JsonObject members)
        {
            foreach (var name in members.Select(member => member.Key).ToList())
            {
                Cover(members[name], covered => members[name] = covered);
            }
        }
        else if (node is JsonArray items)
        {
            foreach (var index in Enumerable.Range(0, items.Count))
            {
                Cover(items[index], covered => items[index] = covered);
            }
        }

        return node;
    }

    private void Cover(JsonNode? value, Action<string> put)
    {
        if (McpMessage.TextOf(value) is not { } text)
        {
            Over(value);
        }
        else if (Over(text) is var covered && covered != text)
        {
            put(covered);
        }
    }

    /// <summary>
    /// One text. The computer's name goes only where Windows puts it in front of an account, because a computer may be
    /// called Server or Windows, and a sentence with that word taken out everywhere would say something else.
    /// </summary>
    internal string Over(string text)
    {
        var covered = Folder(text);

        return computer.Length == 0
            ? covered
            : Replaced(covered, computer + "\\", ".\\", startsAName: true, endsAName: false);
    }

    /// <summary>The name of a snapshot file without the name of the computer this program puts into it.</summary>
    internal string FileName(string name) =>
        computer.Length == 0 ? name : name.Replace("bws-snapshot-" + computer + "-", "bws-snapshot-", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a text holds the sign that stands for the person's folder in the answers. Windows gives it no meaning.</summary>
    internal static bool Marks(string text) =>
        text.Contains(Home + "\\", StringComparison.Ordinal) || text.Contains(Home + "/", StringComparison.Ordinal);

    /// <summary>The person's folder, also where a program wrote its path with slashes.</summary>
    private string Folder(string text) =>
        home.Length == 0 ? text : Covered(Covered(text, home), home.Replace('\\', '/'));

    private static string Covered(string text, string folder) => Replaced(text, folder, Home, startsAName: false, endsAName: true);

    /// <summary>Replaces a text where it is not a part of a longer name.</summary>
    private static string Replaced(string text, string what, string with, bool startsAName, bool endsAName)
    {
        var from = 0;

        while (text.IndexOf(what, from, StringComparison.OrdinalIgnoreCase) is var at and >= 0)
        {
            var end = at + what.Length;
            var whole = (!startsAName || at == 0 || !InAName(text, at - 1))
                && (!endsAName || end == text.Length || !InAName(text, end));

            text = whole ? string.Concat(text.AsSpan(0, at), with, text.AsSpan(end)) : text;
            from = whole ? at + with.Length : end;
        }

        return text;
    }

    /// <summary>Whether a character belongs to a name. A full stop does when the name goes on after it, and not when it ends a sentence.</summary>
    private static bool InAName(string text, int at) => text[at] == '.'
        ? at + 1 < text.Length && char.IsLetterOrDigit(text[at + 1])
        : char.IsLetterOrDigit(text[at]) || text[at] is '-' or '_';
}
