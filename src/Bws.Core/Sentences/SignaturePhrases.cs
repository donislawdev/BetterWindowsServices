using Bws.Core.Snapshots;

namespace Bws.Core.Sentences;

/// <summary>
/// A signature in words, put together once for the window and the command line: its verdict for a list, and the whole of
/// it for a comparison, where a snapshot holds it as one document. The words are each interface's own
/// (<see cref="Sentence"/>).
///
/// <b>An arm per verdict</b>, not only for the two whose member names read wrong (<c>NotSigned</c>,
/// <c>UntrustedRoot</c>): a switch covering two and falling through for the rest would show a word for some verdicts and
/// the name of a value for others, which is what backlog 260 was about.
///
/// <b>The machine readable output does not come through here.</b> <c>--json</c> and the snapshot carry these values under
/// their own names, a frozen contract.
/// </summary>
/// <param name="said">How the interface says a sentence, out of its own language file.</param>
public sealed class SignaturePhrases(Func<Sentence, string> said)
{
    /// <summary>The verdict alone.</summary>
    public string Of(SignatureStatus status) => status switch
    {
        SignatureStatus.Trusted => Say("cell.signature.trusted"),
        SignatureStatus.NotSigned => Say("cell.signature.notSigned"),
        SignatureStatus.UntrustedRoot => Say("cell.signature.untrustedRoot"),
        SignatureStatus.Expired => Say("cell.signature.expired"),
        SignatureStatus.Revoked => Say("cell.signature.revoked"),
        SignatureStatus.Tampered => Say("cell.signature.tampered"),
        _ => Say("cell.unknown")
    };

    /// <summary>
    /// The verdict and who signed, on one line - a name the signature does not vouch for never bare (security report
    /// S-6).
    /// </summary>
    public string Line(BinarySignature signature) => signature switch
    {
        { Publisher: null or "" } => Of(signature.Status),
        { VouchesForPublisher: true } => Say("diff.signature", Of(signature.Status), signature.Publisher),
        _ => Say("diff.signature", Of(signature.Status), Say("cell.publisherNotVerified", signature.Publisher))
    };

    /// <summary>
    /// Both sides of a changed signature in words, or neither (<see cref="TwoSides"/>). The number Windows answered with
    /// and the thumbprint are what the words leave out. Null for one side is a side that holds no signature, or not one
    /// this build can read.
    /// </summary>
    public (string? Before, string? After) Sides(string? before, string? after) =>
        TwoSides.InWords(before, after, json => SignatureDocument.Read(json) is { } signature ? Line(signature) : null);

    private string Say(string name, params object[] facts) => said(new Sentence(name, facts));
}
