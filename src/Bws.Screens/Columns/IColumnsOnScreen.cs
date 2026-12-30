namespace Bws.Screens;

/// <summary>
/// The columns as a list shows them now. What is kept between two starts is asked of this, so keeping them does not know
/// what the list is made of.
/// </summary>
internal interface IColumnsOnScreen
{
    /// <summary>The columns as they stand: their order, which are shown, the widths a person set and the sorting.</summary>
    ColumnLayout Harvest();

    /// <summary>Shows the columns of this plan instead, and names those whose kept width could not be read.</summary>
    IReadOnlyList<string> Reapply(ColumnPlan plan);
}
