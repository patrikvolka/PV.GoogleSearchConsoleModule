using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.Modules;

namespace PV.GoogleSearchConsoleModule.ContentPanel
{
    /// <summary>
    /// Registrace feature <c>PV.GoogleSearchConsoleModule.ContentPanel</c>: panel s daty Search Console v editoru obsahu.
    /// </summary>
    [Feature(ContentPanelConstants.FeatureId)]
    public sealed class ContentPanelStartup : StartupBase
    {
        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddScoped<IContentDisplayDriver, GoogleSearchConsoleContentDisplayDriver>();
            services.AddScoped<ContentPageAddressResolver>();
        }
    }

    /// <summary>
    /// Konstanty feature panelu v editoru obsahu.
    /// </summary>
    public static class ContentPanelConstants
    {
        /// <summary>Id feature.</summary>
        public const string FeatureId = "PV.GoogleSearchConsoleModule.ContentPanel";

        /// <summary>Název části, bez které typ obsahu nemá veřejnou adresu a panel se nezobrazí.</summary>
        public const string AutoroutePartName = "AutoroutePart";

        /// <summary>Název části SEO metadat; když ji typ má, panel se vloží do její záložky SEO.</summary>
        public const string SeoMetaPartName = "SeoMetaPart";
    }
}
