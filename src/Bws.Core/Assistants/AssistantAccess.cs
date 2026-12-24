using System.Text;
using System.Text.Json.Nodes;
using Bws.Core.Snapshots;

namespace Bws.Core.Assistants;

/// <summary>What the file says, and why it says nothing when it is there and cannot be used.</summary>
/// <param name="Reach">How far an assistant may go. Off whenever there is any doubt.</param>
/// <param name="Fault">Why the file was not believed. Null when it was, and when there is no file.</param>
public sealed record AssistantAccessReading(AssistantReach Reach, string? Fault);

/// <summary>
/// How far an assistant may go on this account, kept in <c>bws-assistants.json</c> beside the preferences of the window.
///
/// <para>
/// <b>A file of its own.</b> The preferences are moved aside and written again whenever they do not read, and a
/// permission must not come back by such a road, or be lost by a column being dragged.
/// </para>
/// <para>
/// <b>Read at every request and never remembered</b>, so taking a permission away works at once, in the middle of a
/// conversation, and without starting the assistant app again.
/// </para>
/// <para>
/// <b>What it guards against and what it does not.</b> It is the person's own choice, held in the person's own profile.
/// It keeps an assistant from reaching further than it was told to. A program running as the same person can write this
/// file as it can write any other of theirs, and it could just as well run <c>bws</c> itself.
/// </para>
/// </summary>
public static class AssistantAccess
{
    public const string Name = "bws-assistants.json";

    private const int SchemaVersion = 1;

    /// <summary>The file in a folder, or an empty text where the account has no profile folder.</summary>
    public static string PathIn(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        return folder.Length == 0 ? string.Empty : Path.Combine(folder, Name);
    }

    public static AssistantAccessReading Read(string folder)
    {
        var path = PathIn(folder);

        if (path.Length == 0)
        {
            return new(AssistantReach.Off, null);
        }

        try
        {
            return PreferencesDocument.ReadText(path) is { } text
                ? Understood(text)
                : new(AssistantReach.Off, "It is larger than such a file can be.");
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            // No file is a person who has not chosen yet. Anything else in the way is said, a folder of that name too.
            return new(AssistantReach.Off, refused is FileNotFoundException or DirectoryNotFoundException ? null : refused.Message);
        }
    }

    /// <summary>What the text of the file allows. Everything it does not say plainly is a no.</summary>
    internal static AssistantAccessReading Understood(string text)
    {
        var (tree, fault) = StrictJson.Read(text);

        if (fault is not null)
        {
            return new(AssistantReach.Off, fault);
        }

        if (tree is not JsonObject root
            || root["schemaVersion"] is not JsonValue stated
            || !stated.TryGetValue<int>(out var version))
        {
            return new(AssistantReach.Off, "It is not a file of this program.");
        }

        if (version != SchemaVersion)
        {
            return new(AssistantReach.Off, "It was written by another version of this program.");
        }

        return root["allow"] is JsonValue word
            && word.TryGetValue<string>(out var typed)
            && AssistantReachWords.Named(typed) is { } reach
                ? new(reach, null)
                : new(AssistantReach.Off, "It does not say how far an assistant may go.");
    }

    /// <summary>Writes the choice, whole or not at all.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">Windows refused.</exception>
    public static void Write(string folder, AssistantReach reach)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        Directory.CreateDirectory(folder);

        var document = new JsonObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["allow"] = AssistantReachWords.Of(reach)
        };

        AtomicFile.Write(PathIn(folder), document.ToJsonString(Indented) + Environment.NewLine);
    }

    private static readonly System.Text.Json.JsonSerializerOptions Indented = new() { WriteIndented = true };
}
