namespace Bws.Gui.ViewModels;

/// <summary>
/// One line of a list on the settings page where one line is picked - a language, how far an assistant may go, an app.
/// Drawn by SettingOptionTemplate in Themes/Settings.xaml.
/// </summary>
/// <param name="group">
/// The list this line belongs to, from <see cref="NewGroup"/>. Each button stands in a presenter of its own, and WPF
/// would otherwise make each one a group of one.
/// </param>
/// <param name="label">What the line says.</param>
/// <param name="what">What the person gets from it, under the line - or nothing where the line says it all.</param>
/// <param name="isOn">Whether it is marked to begin with.</param>
public abstract class SettingOption(string group, string label, string? what, bool isOn) : Observable
{
    private bool _isOn = isOn;

    /// <summary>
    /// The name of one list. Another one every time, because WPF keeps one mark to a name in the whole window, and a
    /// window can hold the same list twice - the sheet of samples does.
    /// </summary>
    internal static string NewGroup() => Guid.NewGuid().ToString();

    public string Group { get; } = group;

    public string Label { get; } = label;

    public string? What { get; } = what;

    /// <summary>
    /// The radio button's mark. Only the arriving true is acted on, for the reason ScopeChoice.IsOn gives:
    /// the group tells the line being left that it is off before it tells the new one it is on.
    /// </summary>
    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (Set(ref _isOn, value) && value)
            {
                Chosen();
            }
        }
    }

    /// <summary>Moves the mark to where it belongs, when it is not a person who moves it.</summary>
    internal void Mark(bool on) => _ = Set(ref _isOn, on, nameof(IsOn));

    /// <summary>Somebody picked this line.</summary>
    protected abstract void Chosen();
}

/// <summary>A line that stands for one value and hands itself over when it is picked.</summary>
public sealed class SettingOption<T> : SettingOption
{
    private readonly Action<SettingOption<T>> _chosen;

    internal SettingOption(T value, string group, string label, string? what, bool isOn, Action<SettingOption<T>> chosen)
        : base(group, label, what, isOn)
    {
        Value = value;
        _chosen = chosen;
    }

    public T Value { get; }

    protected override void Chosen() => _chosen(this);
}
