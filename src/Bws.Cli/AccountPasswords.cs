using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// Getting the password an account change needs, after the plan is built and before it runs - backlog 555 part (c),
/// the owner's decisions of 2026-11-25: asked in the terminal without echo, once the plan is on the screen, or read
/// from standard input with <c>--password-stdin</c>. Never from the command line, where shell histories and process
/// lists keep it.
///
/// <b>Characters, never a string</b>: what is typed goes key by key into a buffer that is wiped before this returns,
/// and the only copy left is the <see cref="AccountPassword"/> the run wipes when it is done.
/// </summary>
internal static class AccountPasswords
{
    /// <summary>
    /// Longer than any password Windows takes for an account - 256 characters for a domain, fewer for a local one - so a
    /// line this long is something other than a password, such as a file piped in by mistake.
    /// </summary>
    internal const int Longest = 1024;

    /// <summary>Whether a plan needs a password at all - it tries one exactly when it writes an ordinary account.</summary>
    internal static bool Needed(OperationPlan plan) => plan.Steps.Any(step => step.Operation == StepOperation.CheckPassword);

    /// <summary>
    /// The password, or the code to end with and nothing - after saying why on the error channel.
    ///
    /// <b>The preview goes to the error channel first</b> when the question is asked in the terminal: the data channel
    /// carries the finished document and nothing else (the contract in docs/02), and somebody about to type a
    /// password has to see which account it is for and that a wrong one counts towards its lockout.
    /// </summary>
    internal static AccountPassword? For(OperationPlan plan, AccountAsk asked, out int? ended)
    {
        ended = null;

        if (!Needed(plan))
        {
            return null;
        }

        var account = plan.Steps.First(step => step.Operation == StepOperation.CheckPassword).Account!.Account.Name;

        if (asked.PasswordStdin)
        {
            var read = Line(Console.In);

            if (read is null)
            {
                Console.Error.WriteLine(Texts.Of("cli.password.stdinEmpty", account));
                ended = ExitCode.Usage;
            }

            return read;
        }

        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine(Texts.Of("cli.password.noTerminal", account));
            ended = ExitCode.Usage;

            return null;
        }

        Console.Error.Write(PlanText.Render(plan));
        Console.Error.Write(Texts.Of("cli.password.prompt", account));

        var intercepting = Console.TreatControlCAsInput;
        Console.TreatControlCAsInput = true;

        try
        {
            var typed = Typed(() => Console.ReadKey(intercept: true), out var tooLong);

            Console.Error.WriteLine();

            if (typed is null)
            {
                Console.Error.WriteLine(tooLong ? Texts.Of("cli.password.tooLong", account) : Texts.Of("cli.password.cancelled"));
                ended = tooLong ? ExitCode.Usage : ExitCode.Interrupted;
            }

            return typed;
        }
        finally
        {
            Console.TreatControlCAsInput = intercepting;
        }
    }

    /// <summary>
    /// The first line of standard input, without its line ending - or nothing when there is none, it is empty, or it
    /// is longer than any password. Read a character at a time, so the line never becomes a string.
    /// </summary>
    internal static AccountPassword? Line(TextReader input)
    {
        using var scratch = new Scratch(Longest + 1);

        var length = Filled(input, scratch.Buffer);

        if (length > 0 && scratch.Buffer[length - 1] == '\r')
        {
            length--;
        }

        return length is <= 0 or > Longest ? null : AccountPassword.From(scratch.Buffer.AsSpan(0, length));
    }

    /// <summary>The characters of the first line, up to its end - or -1 when it does not fit, which no password does.</summary>
    private static int Filled(TextReader input, char[] buffer)
    {
        var length = 0;

        for (var next = input.Read(); next >= 0 && next != '\n'; next = input.Read())
        {
            if (length == buffer.Length)
            {
                return -1;
            }

            buffer[length++] = (char)next;
        }

        return length;
    }

    /// <summary>
    /// What is typed until Enter, with nothing shown - Backspace takes the last character back, and Ctrl+C or Escape
    /// gives up, which is nothing returned. The keys come from <paramref name="next"/>, the terminal in use and a
    /// scripted list in a test.
    ///
    /// <b>More than any password is nothing returned too, never a password cut short</b>: a paste that long tried as
    /// its first 1024 characters is a wrong password, and a wrong one counts towards the account's lockout.
    /// </summary>
    /// <param name="tooLong">Whether nothing came back because what was typed was longer than any password.</param>
    internal static AccountPassword? Typed(Func<ConsoleKeyInfo> next, out bool tooLong)
    {
        using var scratch = new Scratch(Longest + 1);

        var length = 0;
        ConsoleKeyInfo key;
        tooLong = false;

        while ((key = next()).Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Escape || (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control)))
            {
                tooLong = false;

                return null;
            }

            length = Pressed(key, scratch.Buffer, length);

            // For good once it happens: the characters past the buffer were never kept, so Backspace after them would
            // take back characters from the middle of what was typed.
            tooLong |= length > Longest;
        }

        return tooLong ? null : AccountPassword.From(scratch.Buffer.AsSpan(0, length));
    }

    /// <summary>One key on the way to Enter: Backspace takes the last character back, a printable one is kept.</summary>
    private static int Pressed(ConsoleKeyInfo key, char[] buffer, int length)
    {
        if (key.Key == ConsoleKey.Backspace)
        {
            length = Math.Max(0, length - 1);
            buffer[length] = '\0';

            return length;
        }

        if (char.IsControl(key.KeyChar) || length == buffer.Length)
        {
            return length;
        }

        buffer[length] = key.KeyChar;

        return length + 1;
    }

    /// <summary>
    /// A buffer of characters that does not move and is wiped when it is let go - the only place what somebody types
    /// lives before it becomes an <see cref="AccountPassword"/>.
    /// </summary>
    private sealed class Scratch(int length) : IDisposable
    {
        internal char[] Buffer { get; } = GC.AllocateArray<char>(length, pinned: true);

        public void Dispose() => Array.Clear(Buffer);
    }
}
