using System.Buffers.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bws.Core;

/// <summary>
/// One argument by which a copy of this program tells the window it starts what to open with.
///
/// <para>
/// <b>Read as hostile.</b> Any program of this person can start the window with any argument, also with administrator
/// rights behind the question of Windows, which names this program. So the length is limited before anything is
/// decoded, the text is taken only in the exact shape this program writes, and whoever reads it checks every value.
/// </para>
/// <para>
/// <b>Base64url and not a readable command line.</b> Nobody types it, and it holds no space, quote or backslash for the
/// shell to take another way.
/// </para>
/// </summary>
public static class PassedArgument
{
    /// <summary>The longest one written and read. A command line of Windows holds 32767 characters and other things need room in it.</summary>
    public const int Longest = 8192;

    /// <summary>What stands after the name among the arguments, and whether it was there and could not be read.</summary>
    public static (T? Passed, bool Refused) Read<T>(IReadOnlyList<string> arguments, string name, Func<string, T?> parse)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(parse);

        for (var at = 0; at < arguments.Count; at++)
        {
            if (string.Equals(arguments[at], name, StringComparison.Ordinal))
            {
                var read = at + 1 < arguments.Count ? parse(arguments[at + 1]) : null;

                return (read, read is null);
            }
        }

        return (null, false);
    }

    /// <summary>The argument, or null when it would be longer than the reading side takes.</summary>
    public static string? Write<T>(T wire) =>
        Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(wire)) is { Length: <= Longest } text ? text : null;

    /// <summary>What was written, or null for anything <see cref="Write"/> does not write. The values are still to be checked.</summary>
    public static T? Parse<T>(string text)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length is 0 or > Longest || !Base64Url.IsValid(text))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(Base64Url.DecodeFromChars(text), Strict);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// A member of an enumeration by its exact name and nothing else. Enum.TryParse alone would also take "3", " Stop"
    /// and "Stop, Start". An undefined number prints as itself, so the value has to be a member too.
    /// </summary>
    public static bool Named<T>(string? text, out T value)
        where T : struct, Enum
    {
        value = default;

        return text is not null
            && Enum.TryParse(text, ignoreCase: false, out value)
            && Enum.IsDefined(value)
            && string.Equals(value.ToString(), text, StringComparison.Ordinal);
    }

    private static readonly JsonSerializerOptions Strict = new()
    {
        MaxDepth = 5,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
}
