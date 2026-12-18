using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.Modules;
using PV.GoogleSearchConsoleModule.Audit.Models;
using PV.GoogleSearchConsoleModule.Audit.Services;
using PV.GoogleSearchConsoleModule.ContentPanel;
using PV.GoogleSearchConsoleModule.Indexing.Services;
using PV.GoogleSearchConsoleModule.Models;
using PV.GoogleSearchConsoleModule.Services;

namespace PV.GoogleSearchConsoleModule.Controllers
{
    /// <summary>
    /// Obsah panelu Google Search Console v editoru obsahu. Vrací HTML fragment, který do panelu vloží
    /// <c>content-panel.js</c>.
    /// </summary>
    [Admin]
    [Authorize]
    [Feature(ContentPanelConstants.FeatureId)]
    public sealed class ContentPanelController : Controller
    {
        private readonly IContentManager _contentManager;
        private readonly ContentPageAddressResolver _addressResolver;
        private readonly ISearchConsoleAnalysisService _analysisService;
        private readonly IGoogleSearchConsoleSettingsService _settingsService;
        private readonly IAuthorizationService _authorizationService;
        private readonly IGoogleSearchConsoleErrorLocalizer _errorLocalizer;
        private readonly ILogger<ContentPanelController> _logger;

        /// <summary>
        /// Lokalizace textů controlleru.
        /// </summary>
        internal readonly IStringLocalizer S;

        /// <summary>
        /// Vytvoří instanci controlleru.
        /// </summary>
        /// <param name="contentManager">Správce obsahu (publikovaná verze položky).</param>
        /// <param name="addressResolver">Převod položky na veřejnou adresu.</param>
        /// <param name="analysisService">Souhrn stránky z dat Search Console.</param>
        /// <param name="settingsService">Nastavení modulu (zda je nakonfigurovaný).</param>
        /// <param name="authorizationService">Ověření oprávnění aktuálního uživatele.</param>
        /// <param name="errorLocalizer">Lokalizované hlášky chyb Google Search Console.</param>
        /// <param name="localizer">Lokalizace textů controlleru.</param>
        /// <param name="logger">Logger.</param>
        public ContentPanelController(
            IContentManager contentManager,
            ContentPageAddressResolver addressResolver,
            ISearchConsoleAnalysisService analysisService,
            IGoogleSearchConsoleSettingsService settingsService,
            IAuthorizationService authorizationService,
            IGoogleSearchConsoleErrorLocalizer errorLocalizer,
            IStringLocalizer<ContentPanelController> localizer,
            ILogger<ContentPanelController> logger)
        {
            _contentManager = contentManager;
            _addressResolver = addressResolver;
            _analysisService = analysisService;
            _settingsService = settingsService;
            _authorizationService = authorizationService;
            _errorLocalizer = errorLocalizer;
            S = localizer;
            _logger = logger;
        }

        /// <summary>
        /// Vrátí obsah panelu pro publikovanou verzi položky: souhrn za období z nastavení (web, finální data)
        /// proti předchozímu období, nejčastější dotazy a tipy. Vyžaduje oprávnění
        /// <see cref="Permissions.ViewGoogleSearchConsole"/>.
        /// </summary>
        /// <param name="contentItemId">Id položky obsahu.</param>
        /// <returns>
        /// HTML fragment panelu; <see cref="BadRequestResult"/> bez Id; <see cref="ForbidResult"/> bez oprávnění.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> Index(string? contentItemId)
        {
            if (!await _authorizationService.AuthorizeAsync(User, Permissions.ViewGoogleSearchConsole))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(contentItemId))
            {
                return BadRequest();
            }

            var model = new SearchConsoleContentPanelData();

            if (!await _settingsService.IsConfiguredAsync())
            {
                model.State = SearchConsoleContentPanelState.NotConfigured;
                return PartialView(model);
            }

            // Google zná jen publikovanou verzi a její adresu; rozpracovaný koncept může mít cestu jinou.
            var contentItem = await _contentManager.GetAsync(contentItemId, VersionOptions.Published);
            if (contentItem == null)
            {
                model.State = SearchConsoleContentPanelState.NotPublished;
                return PartialView(model);
            }

            var address = await _addressResolver.ResolveAsync(contentItem, Url);
            if (address == null)
            {
                model.State = SearchConsoleContentPanelState.NoAddress;
                return PartialView(model);
            }

            model.PageUrl = address.Url;

            try
            {
                // Služba je jen se zapnutou feature Indexace.
                if (HttpContext.RequestServices.GetService<IndexingQueryService>() is { } indexing)
                {
                    model.Indexing = await indexing.GetPageAsync(contentItemId);
                }
            }
            catch (Exception ex)
            {
                // Stav indexace je doplněk panelu, jeho chyba nesmí panel zablokovat.
                _logger.LogError(ex, "Načtení stavu indexace pro panel položky {ContentItemId} selhalo", contentItemId);
            }

            try
            {
                // Služba je jen se zapnutou feature Rychlost stránek.
                if (HttpContext.RequestServices.GetService<PageSpeed.Services.PageSpeedQueryService>() is { } pageSpeed)
                {
                    model.PageSpeed = await pageSpeed.FindByUrlAsync(address.Url);
                }
            }
            catch (Exception ex)
            {
                // Rychlost stránky je doplněk panelu, její chyba nesmí panel zablokovat.
                _logger.LogError(ex, "Načtení rychlosti stránky pro panel položky {ContentItemId} selhalo", contentItemId);
            }

            try
            {
                model.Audit = await GetAuditAsync(address.Url);
            }
            catch (Exception ex)
            {
                // Nálezy auditu jsou doplněk panelu, jejich chyba nesmí panel zablokovat.
                _logger.LogError(ex, "Načtení nálezů SEO auditu pro panel položky {ContentItemId} selhalo", contentItemId);
            }

            try
            {
                model.Summary = await _analysisService.GetPageSummaryAsync(new SearchConsoleReportOptions(), address.PageRegex);
                model.State = SearchConsoleContentPanelState.Loaded;
            }
            catch (GoogleSearchConsoleException ex)
            {
                _logger.LogWarning(ex, "Načtení dat panelu Google Search Console selhalo ({Kind})", ex.Kind);
                model.State = SearchConsoleContentPanelState.Error;
                model.Error = _errorLocalizer.GetMessage(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chyba při načítání panelu Google Search Console pro položku {ContentItemId}", contentItemId);
                model.State = SearchConsoleContentPanelState.Error;
                model.Error = S["Could not load data from Google Search Console. Please check the settings."].Value;
            }

            return PartialView(model);
        }

        /// <summary>
        /// Najde nálezy posledního vyhodnoceného SEO auditu pro adresu položky. Služby auditu se berou z kontejneru
        /// volitelně: bez zapnuté feature SEO audit nejsou zaregistrované a panel nálezy nezobrazí.
        /// </summary>
        /// <param name="pageUrl">Veřejná adresa položky.</param>
        /// <returns>Nálezy, nebo <c>null</c>.</returns>
        private async Task<SearchConsoleContentPanelAudit?> GetAuditAsync(string pageUrl)
        {
            var queries = HttpContext.RequestServices.GetService<SeoAuditQueryService>();
            var texts = HttpContext.RequestServices.GetService<SeoAuditRuleTexts>();
            if (queries == null || texts == null || !Uri.TryCreate(pageUrl, UriKind.Absolute, out var pageUri)
                || await queries.GetLatestAnalyzedRunAsync() is not { } run
                || !Uri.TryCreate(run.StartUrl, UriKind.Absolute, out var startUri))
            {
                return null;
            }

            // Audit může procházet jiný host (www, http) než adresa z property: zkusí se cesta na hostu auditu,
            // pak adresa tak, jak je.
            var candidates = new[] { SeoAuditUrl.Normalize(pageUri.PathAndQuery, startUri), SeoAuditUrl.Normalize(pageUrl, startUri) };
            SeoAuditPage? page = null;
            foreach (var candidate in candidates.Where(c => c != null).Select(c => SeoAuditUrl.Key(c!)).Distinct(StringComparer.Ordinal))
            {
                page = await queries.GetPageAsync(run.RunId, candidate);
                if (page != null)
                {
                    break;
                }
            }

            if (page == null)
            {
                return null;
            }

            var issues = page.Issues
                .Select(i => (Issue: i, Rule: SeoAuditRules.Find(i.RuleId)))
                .Where(x => x.Rule != null)
                .OrderBy(x => x.Rule!.Severity)
                .ThenBy(x => x.Rule!.Category)
                .Select(x => new SearchConsoleContentPanelAuditIssue(
                    SeoAuditRuleTexts.GetSeverityCss(x.Rule!.Severity),
                    texts.GetSeverityName(x.Rule.Severity),
                    texts.GetName(x.Issue.RuleId),
                    texts.DescribeDetail(x.Issue)))
                .ToList();

            return new SearchConsoleContentPanelAudit
            {
                RunId = run.RunId,
                StartedUtc = run.StartedUtc,
                PageUrl = page.Url,
                Score = page.Score,
                Issues = issues,
            };
        }
    }
}
