using System.ComponentModel;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Xml;
using Bws.Core.History;
using Windows.Wdk.System.SystemInformation;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.WindowsProgramming;

namespace Bws.Core.Tools;

/// <summary>
/// This machine's answers to the four questions of <see cref="IMemoryIntegrityFacts"/>.
///
/// <b>None of them needs administrator rights</b>: 456 of 456 driver files, the state and 114 events were
/// read by an ordinary session on the owner's machine, 2026-12-23. A refusal still travels as one.
/// </summary>
public sealed class WindowsMemoryIntegrityFacts : IMemoryIntegrityFacts
{
    /// <summary>The class of <c>NtQuerySystemInformation</c> that answers with the options of Code Integrity.</summary>
    private const SYSTEM_INFORMATION_CLASS CodeIntegrity = (SYSTEM_INFORMATION_CLASS)103;

    /// <summary>CODEINTEGRITY_OPTION_HVCI_KMCI_ENABLED - "HVCI is enabled" on Microsoft's page of the class.</summary>
    private const uint Enabled = 0x400;

    /// <summary>CODEINTEGRITY_OPTION_HVCI_KMCI_AUDITMODE_ENABLED - Windows writes down and blocks nothing.</summary>
    private const uint Auditing = 0x800;

    /// <summary>
    /// The Windows folder, asked of the system rather than read from an environment the account running this
    /// lays out - security report S-3.
    /// </summary>
    private readonly string _windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    /// <summary>
    /// Of the documented ways to ask, the one that answers about the Windows that is running. The switch in
    /// the registry says what the NEXT start will do, and the two differ until somebody restarts.
    /// </summary>
    public unsafe Reading<MemoryIntegrityState> State()
    {
        var answer = new SYSTEM_CODEINTEGRITY_INFORMATION { Length = (uint)sizeof(SYSTEM_CODEINTEGRITY_INFORMATION) };
        uint returned = 0;

        var status = Windows.Wdk.PInvoke.NtQuerySystemInformation(
            CodeIntegrity, &answer, (uint)sizeof(SYSTEM_CODEINTEGRITY_INFORMATION), ref returned);

        if (status.Value < 0)
        {
            var code = (int)PInvoke.LsaNtStatusToWinError(status);

            return Reading<MemoryIntegrityState>.Denied(code, ManagerTerms.Describe(code));
        }

        return Reading<MemoryIntegrityState>.Present(StateOf(answer.CodeIntegrityOptions));
    }

    /// <summary>
    /// Auditing is asked about first: Windows sets it beside the other flag, and a machine that only writes
    /// things down does not protect anybody.
    /// </summary>
    internal static MemoryIntegrityState StateOf(uint options) =>
        (options & Auditing) != 0 ? MemoryIntegrityState.AuditOnly
        : (options & Enabled) != 0 ? MemoryIntegrityState.On
        : MemoryIntegrityState.Off;

    /// <summary>
    /// Behind the same fences as <see cref="WindowsBinaryInspector"/>: a path that leaves this machine is not
    /// touched, a path that names a device is not opened, and a file Windows may not show is a refusal rather
    /// than a missing file.
    /// </summary>
    public DriverHeader Header(string file)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (NetworkPath.LeavesThisMachine(file) || !FileShape.NamesAFile(file))
        {
            return DriverHeader.NotChecked(UncheckedReason.NotLookedAt);
        }

        var there = FileOnDisk.Ask(file);

        if (there.Outcome == ReadOutcome.Denied)
        {
            return DriverHeader.NotChecked(UncheckedReason.CouldNotRead, there.ErrorCode, there.Reason);
        }

        return there.Value ? Opened(file) : DriverHeader.Gone;
    }

    private static DriverHeader Opened(string file)
    {
        try
        {
            using var handle = File.OpenHandle(file, FileMode.Open, FileAccess.Read, FileShare.Read);

            if (PInvoke.GetFileType(handle) != FILE_TYPE.FILE_TYPE_DISK)
            {
                return DriverHeader.NotChecked(UncheckedReason.NotLookedAt);
            }

            using var stream = new FileStream(handle, FileAccess.Read);

            return DriverHeader.Of(stream, Ours);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException
                                            or ArgumentException or NotSupportedException)
        {
            var refused = Reading<bool>.Denied(failure.HResult, failure.Message);

            return DriverHeader.NotChecked(UncheckedReason.CouldNotRead, refused.ErrorCode, refused.Reason);
        }
    }

    /// <summary>
    /// The processor of this Windows, not of this program: a 64-bit Intel build runs on an ARM machine, and
    /// the drivers there are ARM ones.
    /// </summary>
    private static Machine Ours => RuntimeInformation.OSArchitecture == Architecture.Arm64 ? Machine.Arm64 : Machine.Amd64;

    /// <summary>
    /// The packages other makers added, each found through the name Windows gave its description file.
    /// Windows' own drivers are left out: they come with Windows and are updated with it.
    /// </summary>
    public Reading<DriverPackages> Packages()
    {
        string[] descriptions;

        try
        {
            descriptions = Directory.GetFiles(Path.Combine(_windows, "INF"), "oem*.inf");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return Reading<DriverPackages>.Denied(failure.HResult, failure.Message);
        }

        var drivers = new List<PackagedDriver>();
        var unread = 0;

        foreach (var description in descriptions.Select(Path.GetFileName).OfType<string>())
        {
            if (Inside(description) is { } files)
            {
                drivers.AddRange(files.Select(file => new PackagedDriver(file, description)));
            }
            else
            {
                unread++;
            }
        }

        return Reading<DriverPackages>.Present(new DriverPackages(drivers, unread));
    }

    /// <summary>The driver files of one package, or null when it could not be looked into.</summary>
    private static string[]? Inside(string package)
    {
        Span<char> buffer = stackalloc char[(int)PInvoke.MAX_PATH];

        if (!PInvoke.SetupGetInfDriverStoreLocation(package, null, null, buffer, out var length)
            || Path.GetDirectoryName(new string(buffer[..((int)length - 1)])) is not { } folder)
        {
            return null;
        }

        try
        {
            return Directory.GetFiles(folder, "*.sys", SearchOption.AllDirectories);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public Reading<CodeIntegrityLog> Log()
    {
        try
        {
            var log = new EventChannel(CodeIntegrityEvents.Channel);
            var oldest = log.Rendered("*", newestFirst: false, limit: 1, ChangeEvents.TimeOf);
            var refusals = log.Rendered(CodeIntegrityEvents.Query, newestFirst: true, limit: int.MaxValue, CodeIntegrityEvents.Refusal);

            return Reading<CodeIntegrityLog>.Present(new CodeIntegrityLog(
                log.Enabled(), oldest.Count == 0 ? null : oldest[0], CodeIntegrityEvents.Newest(refusals)));
        }
        catch (Win32Exception refused)
        {
            return Reading<CodeIntegrityLog>.Denied(refused.NativeErrorCode, ManagerTerms.Describe(refused.NativeErrorCode));
        }
        catch (Exception damaged) when (damaged is InvalidDataException or XmlException)
        {
            return Reading<CodeIntegrityLog>.Denied((int)WIN32_ERROR.ERROR_EVENTLOG_FILE_CORRUPT, damaged.Message);
        }
    }

    public string? OnThisDisk(string recorded) => CodeIntegrityEvents.OnThisDisk(recorded, _windows, VolumeOf(_windows));

    /// <summary>What Windows calls the disk of a folder now, <c>\Device\HarddiskVolume3</c>, or null when it does not say.</summary>
    internal static string? VolumeOf(string folder)
    {
        Span<char> buffer = stackalloc char[(int)PInvoke.MAX_PATH];

        // Several names can come back, the one in use first, each closed by a null character.
        var length = (int)PInvoke.QueryDosDevice(Path.GetPathRoot(folder)?.TrimEnd('\\'), buffer);
        var end = buffer[..length].IndexOf('\0');

        return end > 0 ? new string(buffer[..end]) : null;
    }
}
