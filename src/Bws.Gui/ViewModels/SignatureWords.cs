using Bws.Core;
using Bws.Core.Snapshots;

namespace Bws.Gui.ViewModels;

/// <summary>
/// A signature in words - its state for the list, and the whole of it for a comparison, where the
/// snapshot holds it as one document.
/// </summary>
internal static class SignatureWords
{
    internal static string Of(SignatureStatus status) => status switch
    {
        SignatureStatus.Trusted => Texts.Of("gui.cell.signature.trusted"),
        SignatureStatus.NotSigned => Texts.Of("gui.cell.signature.notSigned"),
        SignatureStatus.UntrustedRoot => Texts.Of("gui.cell.signature.untrustedRoot"),
        SignatureStatus.Expired => Texts.Of("gui.cell.signature.expired"),
        SignatureStatus.Revoked => Texts.Of("gui.cell.signature.revoked"),
        SignatureStatus.Tampered => Texts.Of("gui.cell.signature.tampered"),
        _ => Texts.Of("gui.cell.unknown")
    };

    /// <summary>
    /// The two sides of a signature that differs, or null for both when the words would read the same - a
    /// thumbprint can change under one publisher, and two equal cells would say nothing changed. Null for
    /// one side is a side that holds no signature, or not one this build can read.
    /// </summary>
    internal static (string? Before, string? After) Sides(string? before, string? after)
    {
        var (worded, otherWorded) = (Line(before), Line(after));

        return worded == otherWorded ? (null, null) : (worded, otherWorded);
    }

    /// <summary>The state and who signed it, a name the signature does not vouch for never bare (security report S-6).</summary>
    private static string? Line(string? json) => SignatureDocument.Read(json) switch
    {
        null => null,
        { Publisher: null or "" } signature => Of(signature.Status),
        { VouchesForPublisher: true } signature => Texts.Of("gui.diff.signature", Of(signature.Status), signature.Publisher),
        var signature => Texts.Of("gui.diff.signature", Of(signature.Status), Texts.Of("gui.cell.publisherNotVerified", signature.Publisher))
    };
}
