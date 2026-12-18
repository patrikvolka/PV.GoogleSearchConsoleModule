using Microsoft.AspNetCore.Routing;

namespace PV.GoogleSearchConsoleModule.Models
{
    /// <summary>
    /// Sekce administrace Google Search Console ve společném řádku záložek.
    /// </summary>
    public enum SearchConsoleSection
    {
        /// <summary>Žádná záložka není aktivní (např. detail stránky nebo dotazu).</summary>
        None,

        /// <summary>Přehled.</summary>
        Overview,

        /// <summary>Příležitosti.</summary>
        Opportunities,

        /// <summary>Srovnání období.</summary>
        Comparison,

        /// <summary>Kanibalizace.</summary>
        Cannibalization,

        /// <summary>Historie metrik (feature History).</summary>
        History,

        /// <summary>SEO audit (feature Audit).</summary>
        Audit,

        /// <summary>Indexace (feature Indexing).</summary>
        Indexing,

        /// <summary>Rychlost stránek (feature PageSpeed).</summary>
        PageSpeed,

        /// <summary>SEO úkoly (feature SeoTasks).</summary>
        SeoTasks,
    }

    /// <summary>
    /// Model společného řádku záložek všech sekcí Google Search Console (šablona <c>Views/Shared/_SectionTabs.cshtml</c>).
    /// </summary>
    /// <param name="Active">Aktivní sekce.</param>
    /// <param name="FilterRouteValues">
    /// Route hodnoty filtru (období, typ vyhledávání, značka…), které se přenáší do záložek s daty z Search Console;
    /// <see langword="null"/> = odkazy bez filtru.
    /// </param>
    public sealed record SearchConsoleSectionTabsViewModel(SearchConsoleSection Active, RouteValueDictionary? FilterRouteValues = null)
    {
        /// <summary>
        /// Převede záložku stránek s daty na sekci společného řádku záložek.
        /// </summary>
        /// <param name="tab">Záložka stránek s daty.</param>
        /// <returns>Odpovídající sekce; detail nemá žádnou.</returns>
        public static SearchConsoleSection FromTab(SearchConsoleTab tab) => tab switch
        {
            SearchConsoleTab.Overview => SearchConsoleSection.Overview,
            SearchConsoleTab.Opportunities => SearchConsoleSection.Opportunities,
            SearchConsoleTab.Comparison => SearchConsoleSection.Comparison,
            SearchConsoleTab.Cannibalization => SearchConsoleSection.Cannibalization,
            _ => SearchConsoleSection.None,
        };
    }
}
