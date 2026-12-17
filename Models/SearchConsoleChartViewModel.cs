namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Model grafu vývoje kliknutí a zobrazení (šablona <c>Views/Admin/_OverviewChart.cshtml</c>).
    /// </summary>
    /// <param name="Data">Denní data seřazená podle data.</param>
    /// <param name="FirstIncompleteDate">První den s neúplnými daty; <c>null</c> = všechny dny jsou úplné.</param>
    public sealed record SearchConsoleChartViewModel(IReadOnlyList<SearchConsoleData> Data, DateOnly? FirstIncompleteDate);
}
