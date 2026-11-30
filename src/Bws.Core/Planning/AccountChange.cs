namespace Bws.Core.Planning;

/// <summary>
/// What an ask to change the account an entry runs as carries - spec `C6`, backlog 555 part (c), the owner's
/// decisions of 2026-11-25.
/// </summary>
/// <param name="Account">
/// The account as somebody typed it. Three bare words become the spellings Microsoft documents for them, and every
/// other spelling is written exactly as typed - the manager keeps it exactly as given (measured on the throwaway
/// machine that day), so a way back carrying the spelling the entry had puts back that spelling and nothing else.
/// </param>
/// <param name="Restart">
/// Whether to restart a running entry after the write, so it runs as the new account now rather than from its next
/// start - offered and off unless asked, the owner's decision of 2026-11-25.
/// </param>
/// <param name="RemoveLogonRightFrom">
/// An account to take the right to log on as a service back from, once no service is set to run as it - the way back
/// from a run that granted that right names the account here, the owner's decision of 2026-11-25. Named outright
/// rather than "the account the entry leaves", because between a run and its way back somebody may have moved the
/// entry to a third account.
/// </param>
public sealed record AccountChange(string Account, bool Restart = false, string? RemoveLogonRightFrom = null);

/// <summary>
/// What sort of account a service runs as, which decides the password it is written with and whether it needs the
/// right to log on as a service.
///
/// <b>Read from the SID, never from the spelling</b> (rule 3 of the untouchable rules): a machine in another
/// language spells the built-in accounts in that language, and the SID is the same everywhere.
/// </summary>
public enum AccountKind
{
    /// <summary>S-1-5-18. Written with an empty password, needs no right.</summary>
    LocalSystem,

    /// <summary>S-1-5-19. Written with an empty password, needs no right.</summary>
    LocalService,

    /// <summary>S-1-5-20. Written with an empty password, needs no right.</summary>
    NetworkService,

    /// <summary>
    /// <c>NT SERVICE\</c> and the entry's own name - an identity Windows makes for the service. Written with no
    /// password at all (an empty one is refused 1057, measured), and holding the right through
    /// <c>NT SERVICE\ALL SERVICES</c>.
    /// </summary>
    Virtual,

    /// <summary>An ordinary account of this computer or of a domain. Needs its password and the right.</summary>
    User,

    /// <summary>
    /// A managed service account of a domain - its name ends in a dollar sign. Windows keeps its password, so it is
    /// written with none, and it needs the right. NOT MEASURED: the throwaway machine is in no domain.
    /// </summary>
    Managed
}

/// <summary>
/// One account, as a plan names it: the spelling written to the manager or shown beside a right, the SID that is its
/// identity, and the sort of account it is.
/// </summary>
public sealed record ServiceAccount(string Name, string Sid, AccountKind Kind)
{
    /// <summary>Whether the account is written with a password somebody has to give.</summary>
    public bool NeedsPassword => Kind == AccountKind.User;

    /// <summary>Whether a service running as it needs the right to log on as a service granted to it.</summary>
    public bool NeedsLogonRight => Kind is AccountKind.User or AccountKind.Managed;
}

/// <summary>
/// What a step of the four account kinds is about.
/// </summary>
/// <param name="Account">
/// The account written, whose password is tried, or whose right is granted or taken back.
/// </param>
/// <param name="From">
/// What the entry ran as when the plan was built, exactly as the manager spelled it - the way back writes this
/// spelling, and the run compares it with what the entry runs as just before the write. Carried by the step that
/// writes the account and nothing else - a plan whose entry could not be read is refused rather than built.
/// </param>
/// <param name="DropsInteractive">
/// Whether the write takes away the flag letting the entry interact with the desktop. Windows refuses any account but
/// LocalSystem on an entry carrying it (87, measured on the throwaway machine 2026-11-25), and it does nothing on a
/// machine since Windows Vista - Microsoft's page on interactive services - so the write takes it off in the same call
/// and the plan says so.
/// </param>
/// <param name="FromSid">
/// The SID of <paramref name="From"/>, or nothing when that spelling could not be turned into one. The identity the way
/// back compares (rule 3): <c>.\NAME</c> and <c>COMPUTER\NAME</c> are one account spelled twice.
/// </param>
public sealed record AccountStep(ServiceAccount Account, string? From = null, bool DropsInteractive = false, string? FromSid = null);
