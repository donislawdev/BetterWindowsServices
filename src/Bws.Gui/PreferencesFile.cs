using System.IO;
using System.Text;
using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.Snapshots;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The one file this product keeps for the person rather than for the machine.
///
/// <b>What goes in it is a preference, and that is section H of the specification deciding the
/// filing rather than a naming habit.</b> Tags and notes describe a particular server and travel
/// with it. A column layout describes a person and travels with them - so this lives in the
/// roaming half of the profile, which is the part of Windows that means exactly that, and never
/// beside the machine's own data.
///
/// <b>Beside the executable is NOT read yet, and that is the plan's own division rather than an
/// omission.</b> Section H says a configuration file lying next to the program wins over the one
/// in the profile, and `docs/04` gives that mechanism to `S8` along with the rest of portable
/// mode. When it arrives it adds a place to look before this one - it does not change what is
/// written here or what it is called, which is why the name carries the product: a file called
/// <c>bws-preferences.json</c> can be copied from a profile to a folder full of other people's
/// tools and still be obviously ours.
///
/// <b>It creates its own folder, and this is the boundary `ADR-18` left open.</b> That decision
/// says the tool does not invent directories, and it was written about snapshots, where the path
/// comes from a person who can mistype it - inventing a tree from a typo scatters somebody's files
/// where they will not look for them. Nobody typed this path. The rule that survives both cases is
/// that <b>the tool may create a directory it chose itself and never one it was handed</b>: the
/// profile folder here is created, and a snapshot into a directory that is not there is still
/// refused. Checked against the second case before it was written down, which is rule 12.
/// </summary>
internal sealed class PreferencesFile
{
    /// <summary>
    /// What the file is called, in both of the places section H can put it - the core's name, because the
    /// command line reads this file too (<c>--saved</c>) and both have to look in one place.
    /// </summary>
    internal const string Name = PreferencesDocument.Name;

    /// <summary>The folder in the profile, which is the product's name and nothing else.</summary>
    internal const string Folder = PreferencesDocument.Folder;

    private readonly string _directory;

    /// <summary>
    /// The file in the profile, written the same way whether or not this window runs as administrator.
    ///
    /// <para>
    /// <b>AN ADMINISTRATOR WINDOW WRITES HERE TOO - owner's decision of 2026-11-16, and the limit it
    /// accepts is stated rather than hidden.</b> Where this folder is comes from the account itself:
    /// HKCU User Shell Folders, which the account holds with full control, and the process environment,
    /// which <c>GetFolderPath(ApplicationData)</c> follows and an elevated process inherits. So a program
    /// already running in the same account without elevation can point an elevated window's write
    /// somewhere else. Closing that properly means opening every folder on the way by handle, and it
    /// still could not write into a profile redirected to a network share - the usual arrangement where
    /// this tool is meant to be used. Microsoft does not treat User Account Control as a security
    /// boundary, SECURITY.md says the project does not either, and the README names this one under its
    /// honest limits. The file is read as hostile input either way - the megabyte ceiling and the
    /// strict decoder of PreferencesDocument.ReadText in the core.
    /// </para>
    /// </summary>
    internal PreferencesFile()
        : this(PreferencesDocument.InTheProfile())
    {
    }

    /// <summary>
    /// Somewhere else, which is how a test gets one of these without touching a real profile.
    ///
    /// A seam of the same kind as <see cref="ViewModels.Says.Elevated"/>: the working answer is
    /// the one a person gets, and a test cannot be asked to write into the account it runs as.
    /// </summary>
    internal PreferencesFile(string directory)
    {
        _directory = directory;
    }

    /// <summary>Where the file is, whether or not anything is there.</summary>
    internal string Where => Path.Combine(_directory, Name);

    /// <summary>How far an AI assistant may go, from the small file beside this one that <c>bws mcp</c> reads too.</summary>
    internal AssistantAccessReading Assistants() => AssistantAccess.Read(_directory);

    /// <summary>Keeps how far an AI assistant may go, whole or not at all - or says why it could not be kept.</summary>
    internal string? AllowAssistants(AssistantReach reach)
    {
        if (!HasAPlace)
        {
            return Texts.Of("gui.layout.noProfile");
        }

        try
        {
            AssistantAccess.Write(_directory, reach);

            return null;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return Texts.Of("gui.assistants.notKept", refused.Message);
        }
    }

    /// <summary>
    /// Reads the layout back, moving the file aside if it turns out not to be one.
    ///
    /// <b>Quarantine rather than overwrite</b> - `ADR-18`. A file that will not parse is often the
    /// only remaining trace of what somebody had, and this is a tool whose whole subject is
    /// keeping evidence. It is also the only way the next write can succeed without destroying
    /// something a person may want back.
    /// </summary>
    internal LayoutReading Read()
    {
        string content;

        try
        {
            if (_directory.Length == 0 || !File.Exists(Where))
            {
                // The ordinary first run, and the ordinary answer to somebody deleting the file:
                // nothing is there, nothing went wrong, and the window opens as it always did.
                return new LayoutReading();
            }

            // NEVER READ PAST A MEGABYTE - backlog 308(c). A reader building one string out of every
            // byte at a path that points at something enormous is a window that will not open, with
            // an out of memory failure in place of a sentence. PreferencesDocument.ReadText counts the
            // bytes as they arrive, so a file replaced after any question about its size cannot get
            // round it. This file is twenty short lines, so the ceiling is a thousandfold allowance
            // rather than a limit anybody could meet by using the program - and a file past it is
            // quarantined like any other that turns out not to be a layout, which is also what lets
            // the next write succeed.
            if (PreferencesDocument.ReadText(Where) is not { } text)
            {
                return new LayoutReading
                {
                    Unreadable = Texts.Of("gui.layout.tooBig", PreferencesDocument.Biggest / 1024),
                    MovedAside = Aside()
                };
            }

            content = text;
        }
        // NOT OPENED RATHER THAN UNREADABLE, SINCE 2026-10-05 - G-3. Nobody has seen these bytes, so
        // nothing here may say they are not a layout, and nothing may write over them.
        catch (IOException problem)
        {
            return new LayoutReading { Unopened = problem.Message };
        }
        catch (UnauthorizedAccessException problem)
        {
            return new LayoutReading { Unopened = problem.Message };
        }
        catch (DecoderFallbackException problem)
        {
            // BYTES THAT ARE NOT TEXT THIS BUILD READS ARE REFUSED RATHER THAN GUESSED AT, and
            // until 2026-08-26 this used File.ReadAllText, which substitutes a replacement
            // character for every byte it cannot make sense of and says nothing.
            //
            // SnapshotFiles.ReadText decided the same question the other way round and wrote the
            // measurement down: a snapshot saved once in the machine's code page came back as 297
            // entries changed, none of which had. The stakes here are far smaller - a layout that
            // will not parse goes to quarantine either way - but the two files were answering one
            // question differently, and the one with a measurement behind it is the one to keep.
            //
            // Quarantined like any other file that turns out not to be a layout: it is the only
            // trace of what somebody had, and moving it aside is also what lets the next write
            // succeed. `ADR-18`.
            return new LayoutReading { Unreadable = problem.Message, MovedAside = Aside() };
        }

        var reading = ColumnLayouts.Read(content);

        return reading.Unreadable is null ? reading : reading with { MovedAside = Aside() };
    }

    /// <summary>Whether Windows names a folder for this file at all - an account without a profile has none.</summary>
    internal bool HasAPlace => _directory.Length > 0;

    /// <summary>
    /// The folder in the profile, or an empty name - for the settings page's "Open folder", which hands
    /// the shell nothing it did not work out itself (ExternalLinks.SettingsFolder).
    /// </summary>
    internal static string FolderInTheProfile => PreferencesDocument.InTheProfile();

    /// <summary>
    /// The two choices of the settings page as the file holds them NOW, or nothing - read without moving
    /// the file and without a word from Texts, which is what makes it safe before the first sentence and
    /// before every write (KeptChoices).
    /// </summary>
    internal KeptChoices? PeekChoices() => HasAPlace ? KeptChoices.Peek(Where) : null;

    /// <summary>The top object of the file as it is on disk now, or nothing - KeptChoices.PeekRoot says which files.</summary>
    internal System.Text.Json.Nodes.JsonObject? PeekRoot() => HasAPlace ? KeptChoices.PeekRoot(Where) : null;

    /// <summary>
    /// Whether the file and its folder are there now - for the settings page, which asks when it comes on
    /// screen and after a change it handed out, never from a binding. A profile kept on a share is then asked
    /// once per look rather than once per render, and the sheet of components never asks at all.
    /// </summary>
    internal (bool File, bool Folder) OnDisk() =>
        HasAPlace ? (File.Exists(Where), Directory.Exists(_directory)) : (false, false);

    /// <summary>
    /// Writes the layout, and says what stopped it when something did.
    ///
    /// <b>A sentence back rather than an exception</b>, because every way this fails is an
    /// ordinary fact about somebody's machine - a profile on a share that went away, a folder an
    /// administrator locked down, a disk that is full - and none of them is the window falling
    /// over while somebody is using it.
    /// </summary>
    internal string? Write(ColumnLayouts layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        if (_directory.Length == 0)
        {
            return Texts.Of("gui.layout.noProfile");
        }

        try
        {
            // Before the write rather than inside AtomicFile, which refuses to invent a directory
            // and must keep refusing - see this class's own note about which paths may be created.
            Directory.CreateDirectory(_directory);

            AtomicFile.Write(Where, layout.Render());

            return null;
        }
        catch (IOException problem)
        {
            return problem.Message;
        }
        catch (UnauthorizedAccessException problem)
        {
            return problem.Message;
        }
    }

    /// <summary>
    /// Moves the unreadable file out of the way, and says where it went, or nothing.
    /// </summary>
    private string? Aside()
    {
        try
        {
            return AtomicFile.Quarantine(Where, new SystemClock());
        }
        catch (IOException)
        {
            // It stays where it is, and the window says so by having nowhere to point at. The
            // reason the original file could not be read is what the person needs, and losing it
            // behind a tidying-up failure would replace a real answer with a meaningless one.
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
