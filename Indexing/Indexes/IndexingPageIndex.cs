using PV.GoogleSearchConsoleModule.Indexing.Models;
using YesSql.Indexes;

namespace PV.GoogleSearchConsoleModule.Indexing.Indexes
{
    /// <summary>
    /// Index sledovaných stránek: fronta kontrol (pořadí, poslední kontrola) a filtry přehledu (verdikt, chyba).
    /// </summary>
    public class IndexingPageIndex : MapIndex
    {
        /// <summary>Id položky obsahu.</summary>
        public string ContentItemId { get; set; } = string.Empty;

        /// <summary>Veřejná adresa (zkrácená na <see cref="IndexingPageIndexProvider.MaxUrlLength"/>).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Název položky (zkrácený na <see cref="IndexingPageIndexProvider.MaxTextLength"/>).</summary>
        public string? DisplayText { get; set; }

        /// <summary>Pořadí ve frontě (<see cref="IndexingPriority"/> jako číslo).</summary>
        public int Priority { get; set; }

        /// <summary>
        /// Poslední pokus o kontrolu (UTC); u nikdy nekontrolované stránky <see cref="IndexingPageIndexProvider.NeverInspected"/>.
        /// </summary>
        public DateTime LastInspectedUtc { get; set; }

        /// <summary>Verdikt poslední úspěšné kontroly (<c>PASS</c>, <c>FAIL</c>, <c>NEUTRAL</c>…).</summary>
        public string? Verdict { get; set; }

        /// <summary>Zda poslední pokus o kontrolu selhal.</summary>
        public bool HasError { get; set; }

        /// <summary>
        /// Stav pokrytí poslední úspěšné kontroly anglicky, jak ho vrací Google (zkrácený na
        /// <see cref="IndexingPageIndexProvider.MaxCoverageLength"/>); seskupení podle důvodu.
        /// </summary>
        public string? CoverageState { get; set; }
    }

    /// <summary>
    /// Mapuje <see cref="IndexingPage"/> na <see cref="IndexingPageIndex"/>.
    /// </summary>
    public class IndexingPageIndexProvider : IndexProvider<IndexingPage>
    {
        /// <summary>Největší délka adresy v indexu (delší se zkrátí, dokument ji má celou).</summary>
        public const int MaxUrlLength = 2048;

        /// <summary>Největší délka názvu položky v indexu.</summary>
        public const int MaxTextLength = 255;

        /// <summary>Největší délka verdiktu v indexu.</summary>
        public const int MaxVerdictLength = 30;

        /// <summary>Největší délka stavu pokrytí v indexu.</summary>
        public const int MaxCoverageLength = 150;

        /// <summary>
        /// Hodnota <see cref="IndexingPageIndex.LastInspectedUtc"/> u stránky, která se ještě nekontrolovala. Sloupec
        /// není nullable, aby dotazy fronty porovnávaly jen hodnoty; datum vyhovuje i typu <c>datetime</c> SQL Serveru.
        /// </summary>
        public static readonly DateTime NeverInspected = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc/>
        public override void Describe(DescribeContext<IndexingPage> context)
        {
            context.For<IndexingPageIndex>()
                .Map(page => new IndexingPageIndex
                {
                    ContentItemId = page.ContentItemId,
                    Url = Truncate(page.Url, MaxUrlLength)!,
                    DisplayText = Truncate(page.DisplayText, MaxTextLength),
                    Priority = (int)page.Priority,
                    LastInspectedUtc = page.LastInspectedUtc ?? NeverInspected,
                    Verdict = Truncate(page.Result?.Verdict, MaxVerdictLength),
                    HasError = page.LastError != null,
                    CoverageState = Truncate(page.Result?.CoverageState, MaxCoverageLength),
                });
        }

        /// <summary>
        /// Zkrátí text na délku sloupce.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <param name="length">Největší délka.</param>
        /// <returns>Zkrácený text, nebo <c>null</c>.</returns>
        private static string? Truncate(string? value, int length)
            => value != null && value.Length > length ? value[..length] : value;
    }
}
