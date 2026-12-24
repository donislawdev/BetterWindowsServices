namespace Bws.Cli.Mcp;

/// <summary>How fast an app may ask. One a person works in sends a handful, and one that went wrong sends without end.</summary>
internal sealed class McpPace(TimeProvider time)
{
    /// <summary>How many requests may come at once.</summary>
    internal const int Burst = 100;

    /// <summary>How many come back every second after that.</summary>
    private const int PerSecond = 20;

    private double _left = Burst;
    private long _asked = time.GetTimestamp();

    /// <summary>Whether there is room for one more request now.</summary>
    internal bool Spend()
    {
        var now = time.GetTimestamp();
        _left = Math.Min(Burst, _left + (time.GetElapsedTime(_asked, now).TotalSeconds * PerSecond));
        _asked = now;

        if (_left < 1)
        {
            return false;
        }

        _left--;

        return true;
    }
}
