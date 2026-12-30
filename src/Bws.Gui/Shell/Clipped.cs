using System.Runtime.InteropServices;
using System.Windows;

namespace Bws.Gui;

/// <summary>Words put on the clipboard, for every place in a window that copies something.</summary>
internal static class Clipped
{
    /// <summary>
    /// Puts one string on the clipboard, or says why it could not - and answers whether it is there.
    ///
    /// <b>A refusal is reported rather than swallowed</b>, which is rule 8 arriving somewhere it is easy to think it
    /// does not apply. The clipboard belongs to whatever process grabbed it last, so this genuinely fails on a
    /// working machine - and a copy that quietly did nothing leaves somebody pasting the previous thing they copied
    /// into a command that stops a service.
    /// </summary>
    internal static bool Put(string text, Says says)
    {
        ArgumentNullException.ThrowIfNull(says);

        try
        {
            // The flushing overload, so the text outlives this process. Copying a service name and closing the
            // window is an ordinary thing to do.
            Clipboard.SetDataObject(text, copy: true);

            return true;
        }
        catch (ExternalException refusal)
        {
            says.CouldNotDo(refusal.Message);

            return false;
        }
    }
}
