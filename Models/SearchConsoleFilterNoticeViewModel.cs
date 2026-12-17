namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Model upozornění na použité filtry a čerstvá data (šablona <c>Views/Admin/_FilterNotice.cshtml</c>).
    /// </summary>
    /// <param name="Brand">Skutečně použitý filtr značky.</param>
    /// <param name="IncludesFreshData">Zda data zahrnují čerstvé dny.</param>
    /// <param name="FirstIncompleteDate">První den s neúplnými daty; <c>null</c> = neznámý nebo žádný.</param>
    public sealed record SearchConsoleFilterNoticeViewModel(
        SearchConsoleBrandFilter Brand,
        bool IncludesFreshData,
        DateOnly? FirstIncompleteDate);
}
