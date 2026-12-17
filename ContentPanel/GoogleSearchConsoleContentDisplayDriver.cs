using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.ContentPanel
{
    /// <summary>
    /// Přidá do editoru obsahu panel Google Search Console. Panel je jen zástupný: data si načte skript, až je panel
    /// vidět (<c>content-panel.js</c> → <see cref="Controllers.ContentPanelController"/>), takže otevření editoru
    /// nečeká na Google ani nečerpá kvótu API.
    /// </summary>
    public sealed class GoogleSearchConsoleContentDisplayDriver : ContentDisplayDriver
    {
        /// <summary>Typ tvaru panelu (šablona <c>Views/GoogleSearchConsoleContentPanel.cshtml</c>).</summary>
        public const string ShapeType = "GoogleSearchConsoleContentPanel";

        private readonly IContentDefinitionManager _contentDefinitionManager;
        private readonly IAuthorizationService _authorizationService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;

        /// <summary>
        /// Vytvoří instanci driveru.
        /// </summary>
        /// <param name="contentDefinitionManager">Definice typů obsahu (zda má typ Autoroute a SEO).</param>
        /// <param name="authorizationService">Ověření oprávnění aktuálního uživatele.</param>
        /// <param name="httpContextAccessor">Přístup k aktuálnímu uživateli.</param>
        /// <param name="settingsService">Nastavení modulu (zda je nakonfigurovaný).</param>
        public GoogleSearchConsoleContentDisplayDriver(
            IContentDefinitionManager contentDefinitionManager,
            IAuthorizationService authorizationService,
            IHttpContextAccessor httpContextAccessor,
            IGoogleSearchConsoleSettingsService settingsService)
        {
            _contentDefinitionManager = contentDefinitionManager;
            _authorizationService = authorizationService;
            _httpContextAccessor = httpContextAccessor;
            _settingsService = settingsService;
        }

        /// <inheritdoc/>
        public override async Task<IDisplayResult?> EditAsync(ContentItem contentItem, BuildEditorContext context)
        {
            // Vnořené položky (BagPart, FlowPart, widgety) mají neprázdný prefix; panel patří jen hlavní položce.
            // Nová položka ještě nemá Id ani adresu.
            if (!string.IsNullOrEmpty(context.HtmlFieldPrefix)
                || string.IsNullOrEmpty(contentItem.ContentItemId)
                || string.IsNullOrEmpty(contentItem.ContentType))
            {
                return null;
            }

            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null || !await _authorizationService.AuthorizeAsync(user, Permissions.ViewGoogleSearchConsole))
            {
                return null;
            }

            var typeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(contentItem.ContentType);
            if (typeDefinition == null
                || !typeDefinition.Parts.Any(p => p.PartDefinition.Name == ContentPanelConstants.AutoroutePartName))
            {
                return null;
            }

            if (!await _settingsService.IsConfiguredAsync())
            {
                return null;
            }

            // S částí SEO patří panel jako karta do její záložky, jinak na konec editoru s vlastním rámečkem.
            var hasSeo = typeDefinition.Parts.Any(p => p.PartDefinition.Name == ContentPanelConstants.SeoMetaPartName);

            return Initialize<GoogleSearchConsoleContentPanelViewModel>(ShapeType, model =>
            {
                model.ContentItemId = contentItem.ContentItemId;
                model.InCard = hasSeo;
            }).Location(hasSeo ? "Parts#SEO;50%Google Search Console;90" : "Parts:after");
        }
    }

    /// <summary>
    /// Model zástupného panelu v editoru obsahu.
    /// </summary>
    /// <remarks>
    /// Nesmí být <c>sealed</c>: OrchardCore z modelu tvaru (<c>Initialize&lt;T&gt;</c>) vytváří proxy třídu, která z něj dědí.
    /// </remarks>
    public class GoogleSearchConsoleContentPanelViewModel
    {
        /// <summary>Id položky, pro kterou se načtou data.</summary>
        public string ContentItemId { get; set; } = string.Empty;

        /// <summary>
        /// Zda je panel umístěný v kartě záložky SEO (kartu s nadpisem vykreslí OrchardCore); jinak si šablona
        /// vykreslí vlastní rámeček s nadpisem.
        /// </summary>
        public bool InCard { get; set; }
    }
}
