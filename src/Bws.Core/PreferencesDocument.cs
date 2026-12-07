using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bws.Core;

/// <summary>
/// The file the window keeps for a person - <c>bws-preferences.json</c> in the roaming profile - as far as
/// anything outside the window needs it: where it is, how its bytes are read, and whether they hold a file of
/// this product in a schema this build reads. What a column layout is stays in the window.
///
/// <para>
/// <b>In the core since 2026-12-07, backlog 556 (b), and the reason is the command line.</b>
/// <c>bws list --saved NAME</c> reads one key of this file, and the command line may not depend on the
/// window (rule 2 of CLAUDE.md). The window reads the same file through these same members, so the file is
/// never one thing to the window and another to the command line - two readers of one hostile file drift the
/// first time either is changed, and this file had two inside the window alone until 2026-11-17.
/// </para>
/// <para>
/// <b>The file is hostile input whoever reads it.</b> It belongs to the account, which can replace it with
/// anything, and an elevated window reads it too - so the bytes are counted as they arrive, a decoder refuses
/// what is not text, a key may not appear twice, and nothing here throws over what the file says.
/// </para>
/// </summary>
public static class PreferencesDocument
{
    /// <summary>
    /// What the file is called, in both places section H of the specification can put it - one name, so a
    /// person moving to portable mode copies the file across and it works.
    /// </summary>
    public const string Name = "bws-preferences.json";

    /// <summary>The folder in the profile, which is the product's name and nothing else.</summary>
    public const string Folder = "BetterWindowsServices";

    /// <summary>
    /// The largest the file may be before it is treated as not being one. A megabyte, against a real one of
    /// twenty short lines: not a judgement about how much anybody may keep, but the point past which the thing
    /// at that path is something else.
    /// </summary>
    public const long Biggest = 1024 * 1024;

    /// <summary>
    /// The schema this build writes - 8 since 2026-12-07, when saved searches arrived (<c>docs/02</c>, the
    /// format of the user configuration, says what each version added).
    /// </summary>
    public const int CurrentSchemaVersion = 8;

    /// <summary>
    /// The oldest schema this build reads. Every one of them was written by this product, so an older file is
    /// our own past and is carried forward - only a newer one is somebody else's build and is left alone.
    /// </summary>
    public const int OldestSchemaVersionRead = 1;

    /// <summary>
    /// A key named twice is refused while parsing, as JSON this reader cannot take - backlog 591, owner's
    /// decision 2026-10-17.
    ///
    /// <b>Until then a repeated key took the window down at every start.</b> JsonNode accepts the repeat and
    /// throws ArgumentException at the first look inside the object, which the catch in the window's reader was
    /// never written for, so the file was not even moved aside. Found by the weekly properties over this file
    /// on the day they were written, by a real layout with a piece of it written twice - the way a merge that
    /// kept both sides or a copy pasted once too often leaves it.
    ///
    /// <b>Refused rather than read with one of the two values winning.</b> This program never writes a key
    /// twice, so a second value is somebody else's edit, and choosing either would be guessing which they
    /// meant. Refused, the file goes the way every other unreadable one goes: moved aside and named.
    /// </summary>
    private static readonly JsonDocumentOptions OneValueAKey = new() { AllowDuplicateProperties = false };

    /// <summary>
    /// Word for word the decoder the snapshot reader uses, for the reason written there: bytes that are not
    /// text this build reads are refused rather than guessed at, and a byte order mark is honoured.
    /// </summary>
    private static readonly UTF8Encoding StrictText = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// The folder in the roaming profile, or an empty name when Windows names none.
    ///
    /// <b>An account can genuinely have no application data folder</b> - a service account without a loaded
    /// profile is the ordinary way to meet one - and the answer is to say so rather than to fall back on the
    /// current directory, which is wherever somebody happened to start the program from.
    /// </summary>
    public static string InTheProfile()
    {
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        return roaming.Length == 0 ? string.Empty : Path.Combine(roaming, Folder);
    }

    /// <summary>
    /// The text of the file, or nothing when it holds more than <see cref="Biggest"/> bytes - the one reader of
    /// its bytes for every road that reads it.
    ///
    /// <b>BOUNDED BY THE READ ITSELF, not by a length asked beforehand.</b> The file belongs to the account and
    /// can be replaced between a question about its size and the read after it, and a read with no end of its
    /// own would then build one string out of whatever stands there - rule 25. So the bytes are counted as they
    /// arrive and the read stops one chunk past the ceiling, whatever the file said about itself.
    /// </summary>
    /// <exception cref="IOException">The file could not be opened or read.</exception>
    /// <exception cref="UnauthorizedAccessException">This account may not read it.</exception>
    /// <exception cref="DecoderFallbackException">The bytes are not text this build reads.</exception>
    public static string? ReadText(string path)
    {
        using var stream = File.OpenRead(path);
        using var held = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;

        while ((read = stream.Read(chunk)) > 0)
        {
            held.Write(chunk.AsSpan(0, read));

            if (held.Length > Biggest)
            {
                return null;
            }
        }

        held.Position = 0;

        using var reader = new StreamReader(held, StrictText, detectEncodingFromByteOrderMarks: true);

        return reader.ReadToEnd();
    }

    /// <summary>
    /// What the text of the file holds: its top object and schema, a schema this build does not read, or why
    /// it is not a file of this product at all.
    ///
    /// <b>Returns rather than throws</b>, because a file on disk answers to nobody: it can be edited by hand,
    /// cut short by a full disk, or written by a build that does not exist yet, and none of those is the
    /// reader falling over.
    ///
    /// <b>A file without its columns is not one of ours</b>, whatever else it holds. The window cannot use it
    /// and moves it aside, so nothing else may take anything from it - a language, a saved search - and then
    /// see the window call the same file broken.
    /// </summary>
    public static PreferencesTree Open(string content)
    {
        JsonNode? tree;

        try
        {
            tree = JsonNode.Parse(content, documentOptions: OneValueAKey);
            EveryStringDecodes(tree);
        }
        catch (JsonException problem)
        {
            return new PreferencesTree { Unreadable = problem.Message };
        }
        catch (InvalidOperationException problem)
        {
            // AN ESCAPE THAT IS NOT TEXT - a lone surrogate such as a backslash, u, D800 - is valid JSON, and
            // System.Text.Json throws this when it makes one a string: while parsing for a key, at the first read
            // for a value. Measured on .NET 10.0.15 for CodeRabbit's review of #149: a key with one took the
            // window down at every start and ended bws list --saved with an exception. This program never writes
            // one (its writer puts U+FFFD in its place), so it is somebody else's edit - refused like bytes that
            // are not UTF-8 (StrictText), so the file goes where every unreadable one goes: moved aside and named.
            return new PreferencesTree { Unreadable = problem.Message };
        }

        if (tree is not JsonObject root)
        {
            return new PreferencesTree { Unreadable = "The file does not hold a layout." };
        }

        if (root["schemaVersion"] is not JsonValue stated || !stated.TryGetValue<int>(out var version))
        {
            return new PreferencesTree { Unreadable = "The file does not say which schema it uses." };
        }

        if (version > CurrentSchemaVersion || version < OldestSchemaVersionRead)
        {
            return new PreferencesTree { OtherSchemaVersion = version };
        }

        if (root["columns"] is not JsonArray)
        {
            return new PreferencesTree { Unreadable = "The file names no columns." };
        }

        return new PreferencesTree { Root = root, Version = version };
    }

    /// <summary>
    /// Makes every string value of the tree a string once, so one that is not text throws here, inside
    /// <see cref="Open"/>, rather than in whichever reader asks for it first. Every reader of the file then gets
    /// a tree in which any string can be read - the alternative was a guard at each of the six places that read
    /// one, and the seventh would have been written without it. Keys need nothing: parsing has decoded them.
    /// Recursion is bounded by the parser's depth limit of 64.
    /// </summary>
    /// <exception cref="InvalidOperationException">A string value holds an escape that is not text.</exception>
    private static void EveryStringDecodes(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject members:
                foreach (var member in members)
                {
                    EveryStringDecodes(member.Value);
                }

                break;

            case JsonArray elements:
                foreach (var element in elements)
                {
                    EveryStringDecodes(element);
                }

                break;

            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                _ = value.GetValue<string>();
                break;
        }
    }
}

/// <summary>
/// What <see cref="PreferencesDocument.Open"/> found - exactly one of the three: a top object in a schema this
/// build reads, a schema it does not, or a reason the text is not a file of this product.
/// </summary>
public sealed record PreferencesTree
{
    /// <summary>The top object, when the file is one this build reads. Null otherwise.</summary>
    public JsonObject? Root { get; init; }

    /// <summary>The schema the file says it uses, when <see cref="Root"/> is there.</summary>
    public int Version { get; init; }

    /// <summary>The schema the file says it uses, when this build does not read it - newer, or below one.</summary>
    public int? OtherSchemaVersion { get; init; }

    /// <summary>Why the text is not a file of this product, in English, for a sentence around it.</summary>
    public string? Unreadable { get; init; }
}
