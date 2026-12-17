using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Data.Migration;

namespace PV.GoogleSearchConsoleModule.Widgets
{
    /// <summary>
    /// Založí typ obsahu widgetu Google Search Console pro Admin Dashboard.
    /// </summary>
    /// <remarks>
    /// Stereotyp <c>DashboardWidget</c> zařadí typ do nabídky „Přidat widget“ na dashboardu; část <c>DashboardPart</c>
    /// (pozice a velikost) připojí OrchardCore.AdminDashboard sám. Typ je <c>Securable</c>, takže role bez
    /// <c>ManageAdminDashboard</c> potřebují oprávnění zobrazit obsah tohoto typu.
    /// </remarks>
    public sealed class GoogleSearchConsoleWidgetMigrations : DataMigration
    {
        /// <summary>Název typu obsahu widgetu.</summary>
        public const string ContentType = "GoogleSearchConsoleWidget";

        /// <summary>Stereotyp widgetů Admin Dashboardu.</summary>
        private const string DashboardWidgetStereotype = "DashboardWidget";

        private readonly IContentDefinitionManager _contentDefinitionManager;

        /// <summary>
        /// Vytvoří instanci migrace.
        /// </summary>
        /// <param name="contentDefinitionManager">Správce definic typů obsahu.</param>
        public GoogleSearchConsoleWidgetMigrations(IContentDefinitionManager contentDefinitionManager)
        {
            _contentDefinitionManager = contentDefinitionManager;
        }

        /// <summary>
        /// Založí část a typ obsahu widgetu.
        /// </summary>
        /// <returns>Číslo verze migrace.</returns>
        public async Task<int> CreateAsync()
        {
            await _contentDefinitionManager.AlterPartDefinitionAsync(nameof(GoogleSearchConsoleWidgetPart), part => part
                .WithDisplayName("Google Search Console")
                .WithDescription("Data z Google Search Console na úvodní stránce administrace."));

            await _contentDefinitionManager.AlterTypeDefinitionAsync(ContentType, type => type
                .WithDisplayName("Google Search Console")
                .WithDescription("Přehled výkonu ve vyhledávání, nejčastější dotazy, nejlepší stránky, země nebo zařízení z Google Search Console.")
                .Stereotype(DashboardWidgetStereotype)
                .Securable()
                .WithPart(nameof(GoogleSearchConsoleWidgetPart)));

            return 1;
        }
    }
}
