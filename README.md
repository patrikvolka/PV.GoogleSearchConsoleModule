# PV Google Search Console for Orchard Core

**English** · [Čeština](README.cs.md)

An [Orchard Core](https://orchardcore.net) 3.0.2 (.NET 10) module that shows Google Search Console data in the admin:
clicks, impressions, CTR and average position in Google Search, plus top queries, pages, countries and devices, for
web as well as image, video, news and Discover search, optionally only for brand or non-brand queries and including
fresh data. On top of the data it runs SEO analyses (striking-distance opportunities, low CTR for the position,
comparison with the previous period and year over year, cannibalization) and shows the detail of a single page or
query, optionally also in a panel of the content editor. It reads the data through the Search Analytics API (`Google.Apis.SearchConsole.v1`, REST) using a service account. It
offers an admin dashboard, optional Admin Dashboard widgets and settings on the standard Orchard Core Settings page.
The optional SEO audit feature crawls the website with its own crawler, stores the status and SEO data of the pages
and evaluates them against rules (findings and a score). The optional indexing feature keeps checking through the URL
Inspection API whether the published pages are in the Google index and compares the sitemaps of the website with
Search Console.

The module only reads data. It never changes anything in Search Console and never submits pages to Google. The only
exception is the optional sitemap submission, which has to be allowed explicitly in the settings.

A non-technical guide for site administrators is in [GUIDE.md](GUIDE.md) (Czech: [NAVOD.md](NAVOD.md)).

License: [MIT](LICENSE).

---

## 0. Installation

Requirements: Orchard Core 3.0.2, .NET 10.

1. Clone the repository next to your Orchard Core host application.
2. Add a reference to the module in the host application project:

   ```xml
   <ProjectReference Include="..\PV.GoogleSearchConsoleModule\PV.GoogleSearchConsoleModule.csproj" />
   ```

3. Build and run the application.
4. In the admin, enable the feature "Google Search Console Dashboard" in **Configuration → Features**, and optionally
   "Google Search Console – widgety dashboardu" (dashboard widgets), "Google Search Console – panel v editoru obsahu"
   (content editor panel), "Google Search Console – SEO audit webu" (website SEO audit),
   "Google Search Console – indexace" (indexing), "Google Search Console – rychlost stránek" (page speed),
   "Google Search Console – SEO úkoly" (SEO tasks) and "Google Search Console – historie metrik" (metrics history).
5. Optional: for the Czech admin UI, copy `Localization/cs/PV.GoogleSearchConsoleModule.cs.po` to the
   `Localization/cs/` folder of your host application.
6. The Google-side setup and the admin settings are described in [GUIDE.md](GUIDE.md).

## 1. Features and dependencies

| | |
| --- | --- |
| Feature `PV.GoogleSearchConsoleModule` | "Google Search Console Dashboard", category SEO. Dashboard, settings, AJAX endpoints. |
| Dependencies | `OrchardCore.Admin`, `OrchardCore.Settings`, `OrchardCore.Resources` |
| Feature `PV.GoogleSearchConsoleModule.DashboardWidgets` | "Google Search Console – widgety dashboardu". Admin Dashboard widget. |
| Dependencies | `PV.GoogleSearchConsoleModule`, `OrchardCore.AdminDashboard`, `OrchardCore.Contents` |
| Feature `PV.GoogleSearchConsoleModule.ContentPanel` | "Google Search Console – panel v editoru obsahu". Panel with page data in the editor of items with Autoroute. |
| Dependencies | `PV.GoogleSearchConsoleModule`, `OrchardCore.Contents` |
| Feature `PV.GoogleSearchConsoleModule.Audit` | "Google Search Console – SEO audit webu". Crawls the website, records the status and SEO data of the pages, evaluates rules and a score. |
| Dependencies | `PV.GoogleSearchConsoleModule` |
| Feature `PV.GoogleSearchConsoleModule.Indexing` | "Google Search Console – indexace". Checks the published pages with the URL Inspection API (daily quota, priority queue) and compares the sitemaps of the website with Search Console. |
| Dependencies | `PV.GoogleSearchConsoleModule`, `OrchardCore.Contents`, `OrchardCore.Autoroute` |
| Feature `PV.GoogleSearchConsoleModule.PageSpeed` | "Google Search Console – rychlost stránek". Measures selected pages with the PageSpeed Insights API v5 (Core Web Vitals from CrUX and Lighthouse), the 25-week trend from the CrUX History API, page comparison, history, background schedule. |
| Dependencies | `PV.GoogleSearchConsoleModule` |
| Feature `PV.GoogleSearchConsoleModule.SeoTasks` | "Google Search Console – SEO úkoly". Tasks from the problems of the audit, indexing and page speed sorted by impact (severity × search traffic from GSC), tracking of their resolution, an overall SEO score and its history, a weekly summary e-mail, CSV export. The sources and `IEmailService` (OrchardCore.Email) are optional services. |
| Dependencies | `PV.GoogleSearchConsoleModule` |
| Feature `PV.GoogleSearchConsoleModule.History` | "Google Search Console – historie metrik". Daily site totals and monthly snapshots of the top pages and queries (Web type, final data) stored permanently, overview by month and year with the year-over-year change, comparison of two months, totals of a compared period older than 16 months on the Comparison tab. |
| Dependencies | `PV.GoogleSearchConsoleModule` |
| License | MIT, no license key |
| NuGet | `AngleSharp` 1.11.4 (HTML parser of the audit), `Google.Apis.Auth` 1.77.0, `Google.Apis.SearchConsole.v1` 1.75.0.4234, `OrchardCore.AdminDashboard`, `OrchardCore.Autoroute.Core` (`AutoroutePartIndex` for indexing), `OrchardCore.DisplayManagement`, `OrchardCore.Email.Abstractions` (`IEmailService` for the weekly summary), `OrchardCore.Module.Targets`, `OrchardCore.Navigation.Core`, `OrchardCore.Settings` (all 3.0.2) |

The module version matches the Orchard Core version it targets (`<Version>` in the csproj, `Version` in
`Manifest.cs`, `ModuleVersion` of the resources).

**The main feature is declared explicitly in `Manifest.cs`.** Once a module has any `[assembly: Feature]`, Orchard
Core does not create a feature from `[assembly: Module]`. Types without a `[Feature]` attribute (Startup, controller,
menu, settings driver) belong to the feature whose Id equals the module Id. Without the explicit declaration the
services would not be registered and the widget driver would fail on a missing `IGoogleSearchConsoleService`.

The widgets and the content editor panel are separate features so that the main module does not force
OrchardCore.AdminDashboard and OrchardCore.Contents to be enabled, and everyone enables only what they want.

## 2. Project structure

| Path | Contents |
| --- | --- |
| `Manifest.cs` | module, main feature and the widget, content editor panel, SEO audit and indexing features |
| `Startup.cs` | registration of the main feature services, site display driver, resources, menu and permissions |
| `Permissions.cs` | `ManageGoogleSearchConsole`, `ViewGoogleSearchConsole` (section 9) |
| `AdminMenu.cs` | menu items Tools → Analytics and Settings → Integrations |
| `ResourceManagementOptionsConfiguration.cs` | Chart.js, module scripts and styles (section 8) |
| `Controllers/AdminController.cs` | dashboard (`Index`), opportunities (`Opportunities`), comparison (`Comparison`), cannibalization (`Cannibalization`), detail (`Detail`), `GetDashboardData`, `TestConnection`, `Settings` redirect |
| `Drivers/GoogleSearchConsoleSettingsDisplayDriver.cs` | settings editor (`SiteDisplayDriver<GoogleSearchConsoleSettings>`) |
| `Models/GoogleSearchConsoleSettings.cs` | settings stored in site settings, period constants |
| `Models/GoogleSearchConsoleSettingsViewModel.cs` | settings form (shared by the editor and the connection test) |
| `Models/SearchConsoleData.cs` | row models (`SearchConsoleMetrics` and derived types), `SearchConsoleDashboardData`, `SearchConsoleTotals` |
| `Models/SearchConsoleQuery.cs` | generic query (`SearchConsoleQuery`, `SearchConsoleRow`), dimensions, search type, data state, filters |
| `Models/SearchConsoleOpportunities.cs` | opportunity analysis results |
| `Models/SearchConsoleComparisonData.cs` | period comparison results |
| `Models/SearchConsoleDetailData.cs` | page or query detail (`SearchConsoleDetailKind`) |
| `Models/SearchConsoleCannibalizationData.cs` | cannibalization results |
| `Models/SearchConsoleChartViewModel.cs` | trend chart model |
| `Models/SearchConsoleReportOptions.cs` | page options (`SearchConsoleReportOptions`), brand filter, comparison mode, `SearchConsoleQueryResult` |
| `Models/SearchConsoleReportRequest.cs` | page parameters from the URL (`days`, `type`, `brand`, `fresh`, `compare`, `page`, `query`) |
| `Models/SearchConsoleFilterNoticeViewModel.cs`, `SearchConsoleComparisonTableViewModel.cs` | partial view models |
| `Models/SearchConsoleToolbarViewModel.cs` | tabs and the period and search type filter |
| `Services/IGoogleSearchConsoleService.cs`, `GoogleSearchConsoleService.cs` | Search Analytics API queries (paging), cache, error mapping |
| `Services/SearchConsoleAnalysisService.cs` | `ISearchConsoleAnalysisService`: analyses on top of `QueryRowsAsync` |
| `Services/SearchConsoleOpportunityAnalyzer.cs` | striking distance and low CTR calculations (pure functions) |
| `Services/SearchConsoleCannibalizationAnalyzer.cs` | cannibalization calculation (pure function) |
| `Services/SearchConsoleCtrCurve.cs` | indicative expected CTR by position |
| `Services/SearchConsoleComparison.cs` | pairing rows of two periods (new, lost, changes) |
| `Services/SearchConsoleReportFilters.cs` | filters, period and data state from the options, URL value conversions |
| `Services/SearchConsoleSearchTypes.cs` | search type to API/URL value conversion, Discover and Google News limits |
| `Services/IGoogleSearchConsoleSettingsService.cs`, `GoogleSearchConsoleSettingsService.cs` | reading settings with the decrypted key (per-request cache) |
| `Services/GoogleSearchConsoleSettingsValidator.cs` | settings form validation and property normalization |
| `Services/GoogleSearchConsoleKeyProtector.cs` | service account key encryption (Data Protection) |
| `Services/ServiceAccountKeyParser.cs` | JSON key check (`type`, `client_email`, `private_key`) |
| `Services/GoogleSearchConsoleClientProvider.cs` | shared `SearchConsoleService` (tenant singleton) |
| `Services/GoogleSearchConsoleCache.cs` | in-memory cache keyed by tenant and property |
| `Services/SearchConsoleDateRange.cs` | query period calculation (data delay, Pacific time) |
| `Services/GoogleSearchConsoleException.cs` | exception with an error kind (`GoogleSearchConsoleErrorKind`) |
| `Services/GoogleSearchConsoleErrorLocalizer.cs` | localized error messages (controller, driver, widget) |
| `Services/SearchConsoleDisplayNames.cs` | readable device and country names |
| `Widgets/` | widget feature: part, driver, migrations, startup, view models |
| `Views/Admin/Index.cshtml` | dashboard |
| `Views/Admin/Opportunities.cshtml` | Opportunities tab |
| `Views/Admin/Comparison.cshtml` | Comparison tab |
| `Views/Admin/Cannibalization.cshtml` | Cannibalization tab |
| `Views/Admin/Detail.cshtml` | page or query detail |
| `ContentPanel/` | content editor panel feature: startup and constants, `GoogleSearchConsoleContentDisplayDriver`, `ContentPageAddressResolver` |
| `Controllers/ContentPanelController.cs` | HTML fragment of the panel (ContentPanel feature) |
| `Models/SearchConsolePageSummaryData.cs`, `SearchConsoleContentPanelData.cs` | page summary and panel state |
| `Services/SearchConsolePageAddress.cs` | public address of a page and the regular expression of its variants (pure function) |
| `Views/GoogleSearchConsoleContentPanel.cshtml` | placeholder panel in the editor |
| `Views/ContentPanel/Index.cshtml` | panel content |
| `Audit/` | SEO audit feature: `AuditStartup` (+ `AuditConstants`), `SeoAuditMigrations`, `SeoAuditBackgroundTask`, `SeoAuditSettingsDisplayDriver`, `SeoAuditAdminMenu` |
| `Audit/Models/` | `SeoAuditSettings` (+ view model), `SeoAuditRun`, `SeoAuditPage`, `SeoAuditIssue` (+ `SeoAuditSeverity`, `SeoAuditCategory`) |
| `Audit/Indexes/SeoAuditIndexes.cs` | `SeoAuditRunIndex`, `SeoAuditPageIndex`, `SeoAuditIssueIndex` and their providers |
| `Audit/Services/` | crawler (`SeoAuditCrawler`, `RobotsTxtRules`, `SitemapParser`, `SeoAuditHtmlParser`, `SeoAuditUrl`), run (`SeoAuditCoordinator`, `SeoAuditLauncher`, `SeoAuditRunner`), evaluation (`SeoAuditRules`, `SeoAuditAnalyzer`, `SeoAuditStructuredData`, `SeoAuditAnalysisService`, `SeoAuditRuleTexts`), queries (`SeoAuditQueryService`), export (`SeoAuditCsvExporter`), content item by address (`SeoAuditContentLocator`) |
| `Controllers/AuditController.cs` | SEO audit pages, start, stop, progress, findings, address detail, re-evaluation |
| `Views/SeoAuditSettings.Edit.cshtml` | SEO audit section on the settings page |
| `Views/Audit/Index.cshtml`, `Run.cshtml`, `Issue.cshtml`, `Detail.cshtml` | list of runs, run results (findings and addresses), pages with a rule finding, address detail |
| `Indexing/` | indexing feature: `IndexingStartup` (+ `IndexingConstants`), `IndexingMigrations`, `IndexingBackgroundTask`, `IndexingSettingsDisplayDriver`, `IndexingAdminMenu` |
| `Indexing/Models/` | `IndexingSettings` (+ view model), `IndexingPage` (+ `IndexingInspection`, `IndexingRichResult`, `IndexingPriority`), `IndexingState`, `IndexingSitemapReport` (+ `IndexingGoogleSitemap`, `IndexingSiteSitemap`, `IndexingSitemapSource`, `IndexingSitemapPage`) |
| `Indexing/Indexes/IndexingPageIndex.cs` | `IndexingPageIndex` and its provider |
| `Indexing/Services/` | API client (`UrlInspectionClient`), quota (`IndexingQuota`), addresses (`IndexingAddressBuilder`), synchronization (`IndexingPageSync`), inspections (`IndexingInspector`, `IndexingCoordinator`), queries (`IndexingQueryService`), texts (`IndexingTexts`), sitemaps (`IndexingSitemapService`) |
| `Controllers/IndexingController.cs` | indexing overview, detail, manual inspection, synchronization, sitemaps |
| `Views/IndexingSettings.Edit.cshtml`, `Views/Indexing/Index.cshtml`, `Views/Indexing/Detail.cshtml` | indexing section on the settings page, indexing overview, detail of a tracked page |
| `Views/Indexing/Sitemaps.cshtml`, `Views/Indexing/_Tabs.cshtml` | Sitemaps tab, indexing tabs |
| `Views/Shared/_IndexingStatus.cshtml` | indexing status of one page (editor panel, audit address detail) |
| `PageSpeed/` | page speed feature: `PageSpeedStartup` (+ `PageSpeedConstants`), `PageSpeedMigrations`, `PageSpeedBackgroundTask`, `PageSpeedSettingsDisplayDriver`, `PageSpeedAdminMenu` |
| `PageSpeed/Models/` | `PageSpeedSettings` (+ view model), `PageSpeedMeasurement` (+ `PageSpeedStrategy`, `PageSpeedFieldData`, `PageSpeedFieldMetric`, `PageSpeedOpportunity`), `PageSpeedState`, `PageSpeedCruxHistoryStore` (+ `PageSpeedCruxHistory`) |
| `PageSpeed/Indexes/PageSpeedMeasurementIndex.cs` | `PageSpeedMeasurementIndex` and its provider |
| `PageSpeed/Services/` | API clients (`PageSpeedClient`, `PageSpeedException`, `PageSpeedCruxClient`), key encryption (`PageSpeedApiKeyProtector`), page list (`PageSpeedPages`), run (`PageSpeedCoordinator`, `PageSpeedLauncher`, `PageSpeedRunner`), queries (`PageSpeedQueryService`), thresholds, formatting and texts (`PageSpeedTexts`) |
| `Controllers/PageSpeedController.cs` | page speed overview, comparison and detail, start, stop, progress |
| `Views/PageSpeedSettings.Edit.cshtml`, `Views/PageSpeed/Index.cshtml`, `Views/PageSpeed/Compare.cshtml`, `Views/PageSpeed/Detail.cshtml`, `Views/PageSpeed/_Tabs.cshtml` | page speed section on the settings page, overview, page comparison, page detail, Overview / Page comparison tabs |
| `Views/Shared/_PageSpeedStatus.cshtml` | speed of one measured page (editor panel) |
| `SeoTasks/` | SEO tasks feature: `SeoTasksStartup` (+ `SeoTasksConstants`), `SeoTaskMigrations`, `SeoTaskBackgroundTask`, `SeoTaskSettingsDisplayDriver`, `SeoTasksAdminMenu` |
| `SeoTasks/Models/` | `SeoTask` (+ `SeoTaskSource`, `SeoTaskSeverity`, `SeoTaskStatus`), `SeoTaskState` (+ `SeoScorePoint`), `SeoTaskSettings` (+ view model) |
| `SeoTasks/Indexes/SeoTaskIndex.cs` | `SeoTaskIndex` and its provider |
| `SeoTasks/Services/` | calculations (`SeoTaskScoring`, `SeoTaskCodes`), collecting problems and traffic (`SeoTaskCollector`, `SeoTaskProblem`, `SeoTaskCollection`), recalculation, queries and status changes (`SeoTaskService`, `SeoTaskCoordinator`), texts (`SeoTaskTexts`), weekly e-mail (`SeoTaskReportService`), export (`SeoTaskCsvExporter`) |
| `Controllers/SeoTasksController.cs`, `Views/SeoTasks/Index.cshtml` | SEO tasks summary page, recalculation, status changes, CSV export, sending the summary manually |
| `Views/SeoTaskSettings.Edit.cshtml` | SEO tasks section (weekly e-mail) on the settings page |
| `History/` | metrics history feature: `HistoryStartup` (+ `HistoryConstants`), `HistoryMigrations`, `HistoryBackgroundTask`, `HistoryAdminMenu` |
| `History/Models/` | `SearchConsoleDailyMetric`, `SearchConsoleHistoryState`, `SearchConsoleMonthlySnapshot` (+ `SearchConsoleSnapshotRow`) |
| `History/Indexes/SearchConsoleDailyMetricIndex.cs` | `SearchConsoleDailyMetricIndex`, `SearchConsoleMonthlySnapshotIndex` and their providers |
| `History/Services/SearchConsoleHistoryService.cs` | synchronization, loading, totals and monthly/yearly sums (`SearchConsoleHistoryService`, `SearchConsoleHistoryCoordinator`, `SearchConsoleHistoryPeriod`) |
| `Controllers/HistoryController.cs`, `Views/History/Index.cshtml` | history page, manual update |
| `Views/Admin/_OverviewChart.cshtml` | trend chart (dashboard and detail) |
| `Views/Admin/_Toolbar.cshtml` | shared tabs and filter (period, search type, brand, fresh data, comparison mode) |
| `Models/SearchConsoleSectionTabsViewModel.cs`, `Views/Shared/_SectionTabs.cshtml` | shared row of tabs of all sections (enum `SearchConsoleSection`) |
| `Views/Admin/_FilterNotice.cshtml` | notices about the brand filter and fresh data |
| `Views/Admin/_ComparisonTable.cshtml` | comparison table (changes, new, lost) |
| `Views/GoogleSearchConsoleSettings.Edit.cshtml` | settings editor |
| `Views/GoogleSearchConsoleWidget.cshtml`, `GoogleSearchConsoleWidgetPart.Edit.cshtml` | widget and its editor |
| `Views/NavigationItemText-googleSearchConsoleSettings.Id.cshtml` | icon of the settings menu item |
| `wwwroot/js/` | `dashboard.js` (chart), `settings.js` (connection test), `region-names.js` (country names), `content-panel.js` (loading the editor panel), `audit.js` (audit progress), `pagespeed.js` (measurement progress), `pagespeed-charts.js` (page speed charts) |
| `wwwroot/css/search-console.css` | styles of the dashboard, editor and widget |
| `wwwroot/lib/chart.js/chart.umd.min.js` | local copy of Chart.js 4.4.7 (MIT license) |
| `Localization/cs/PV.GoogleSearchConsoleModule.cs.po` | Czech translation (section 11) |

## 3. Settings

### Storage (`GoogleSearchConsoleSettings`)

Stored in site settings under the key `GoogleSearchConsoleSettings`. Read through
`IGoogleSearchConsoleSettingsService.GetSettingsAsync()`: `site.GetOrCreate<GoogleSearchConsoleSettings>()`, a copy,
key decryption and a per-request cache (the service is scoped). Each call returns a new copy, so the decrypted key never
ends up in the cached shared site instance. If reading fails, the service logs the error and returns default settings.

| Property | Default | Meaning |
| --- | --- | --- |
| `IsEnabled` | `false` | module enabled |
| `SiteUrl` | `null` | property: `https://example.com/` (URL prefix, always with a trailing slash) or `sc-domain:example.com` (domain) |
| `ServiceAccountKey` | `null` | service account JSON key, **encrypted in storage** (prefix `protected:`) |
| `DataRetentionDays` | `30` | displayed period in days, 7–480 (`MinDays`/`MaxDays`). The name is kept for compatibility; the module stores no data. |
| `BrandRegex` | `null` | regular expression for brand queries (RE2, at most 4096 characters); empty = the brand filter is not offered |

`IsConfiguredAsync()` returns `true` only when the module is enabled and has both a property and a key.

### Key encryption

`GoogleSearchConsoleKeyProtector` (singleton) uses the tenant's Data Protection (purpose
`PV.GoogleSearchConsoleModule.ServiceAccountKey`). An older unencrypted value (no prefix) is used as-is when read and
gets encrypted on the next save. If the key cannot be decrypted (different Data Protection keys: a move without
`App_Data`, settings exported to another instance), an error is logged and the module behaves as not configured.
Do not change the purpose or the prefix, otherwise stored keys can no longer be read.

The key content is **never logged** and never written back into the form, not even after a validation error.

### Settings editor

`GoogleSearchConsoleSettingsDisplayDriver`, group `googlesearchconsole` (`/Admin/Settings/googlesearchconsole`),
permission `ManageGoogleSearchConsole`.

- The form, antiforgery token and Save button come from the Orchard Core Settings page. The driver returns the editor
  only with the permission, otherwise `null`.
- Validation is done by `GoogleSearchConsoleSettingsValidator.Validate(model, storedKey, requireConnection, modelState, prefix)`:
  - property: `sc-domain:` without spaces, slashes and colons, or an absolute `http(s)` URL without query and fragment;
    a URL prefix gets a trailing "/",
  - a newly pasted key must be a service account JSON (`ServiceAccountKeyParser`),
  - period 7–480 days (a conversion error of a non-numeric value is already reported by the model binder),
  - brand expression: at most 4096 characters, must compile in .NET and must not contain constructs RE2 does not
    support (`(?=`, `(?!`, `(?<=`, `(?<!`, `\1`–`\9`, `\k<`). This does not guarantee full RE2 compatibility;
    a syntax error is then returned by the API when data is loaded,
  - with the module enabled, both property and key are required.
- Key: empty field = keep the stored key, pasted JSON = replace, `RemoveServiceAccountKey` = remove.
- On a validation error the driver leaves the settings unchanged and Orchard Core does not save the site. Fields are
  rendered from ModelState. The key textarea does not use `TextAreaFor`/`asp-for` (it would fill in the posted value
  from ModelState); the prefixed name is built by `Html.NameFor`.
- Checkboxes use `Html.CheckBoxFor` so that the hidden `false` is added.
- After a valid save the driver calls `IGoogleSearchConsoleCache.Invalidate()` and, with the module enabled,
  `TestConnectionAsync(settings)` with the **posted** values (Orchard Core saves the site only after the drivers). The
  result goes to notifications next to the standard "Site settings updated successfully".
- The old address `/Admin/PV.GoogleSearchConsoleModule/Admin/Settings` only redirects to the settings group.

## 4. Loading data (`IGoogleSearchConsoleService`)

```csharp
Task<SearchConsoleDashboardData> GetDashboardDataAsync(SearchConsoleReportOptions? options = null);
Task<SearchConsoleQueryResult> QueryAsync(SearchConsoleQuery query);
Task<IReadOnlyList<SearchConsoleRow>> QueryRowsAsync(SearchConsoleQuery query);
Task<List<SearchConsoleQueryData>> GetTopQueriesAsync(int days = 30, int rowLimit = 10);
Task<List<SearchConsolePageData>> GetTopPagesAsync(int days = 30, int rowLimit = 10);
Task<List<SearchConsoleCountryData>> GetTopCountriesAsync(int days = 30, int rowLimit = 10);
Task<List<SearchConsoleDeviceData>> GetDeviceBreakdownAsync(int days = 30);
Task<List<SearchConsoleData>> GetOverviewDataAsync(int days = 30);
Task TestConnectionAsync(GoogleSearchConsoleSettings? settings = null);
```

- **Module not configured:** data methods return empty data (no exception). Callers should check
  `IsConfiguredAsync()` first to show a message to the user.
- **The period** is computed by `SearchConsoleDateRange.ForLastDays(days)`: the number of days is clamped to 7–480 and
  the period ends `DataDelayDays` (3) days before today in Pacific time (`America/Los_Angeles`, UTC fallback). Data for
  the last days is incomplete in Search Console and the chart would drop to zero at the end. `days = null` means the
  period from the settings.
- **The dashboard** runs 5 queries (dimensions `date`, `query`, `page`, `country`, `device`) concurrently via
  `Task.WhenAll`. Settings are loaded once beforehand; the parallel branches touch only singletons (client, cache),
  not scoped services with a YesSql session.
- All queries go through `QueryRowsCoreAsync(settings, SearchConsoleQuery)`; single-dimension methods only convert
  the rows to their models. The API returns rows sorted by clicks; only the time series is sorted (by date).
- **Search type** (`SearchConsoleSearchType` → parameter `type`: `web`, `image`, `video`, `news`, `discover`,
  `googleNews`). Discover and Google News have neither the `query` dimension nor a position
  (`SearchConsoleSearchTypes.SupportsQueries`): the dashboard does not load queries for them and shows the position
  as "—"; a query with a `query` dimension or filter throws `ArgumentException`. Widgets always use web, final data
  and no brand filter.
- **Page options** (`SearchConsoleReportOptions`: `Days`, `SearchType`, `Brand`, `IncludeFreshData`) are turned
  into the period, data state and filters by `SearchConsoleReportFilters` (`GetRange`, `GetDataState`, `Build`).
- **Brand filter:** `Brand`/`NonBrand` adds a `query` filter with `includingRegex`/`excludingRegex` and the
  `BrandRegex` expression. It applies only with the expression filled in and for types with queries
  (`IsBrandFilterActive`); otherwise it is silently ignored and the models return `Brand = All`. It filters all
  queries of the page (including the time series, pages, countries and devices). When filtering by query, Google omits
  anonymized queries, so totals are lower.
- **Fresh data:** `IncludeFreshData` = `dataState = all` and the period ends `FreshDataDelayDays` (1) day before
  today instead of 3 days. The API then returns `firstIncompleteDate` in its metadata; the dashboard passes it to the
  chart (`incompleteFrom`) and `dashboard.js` draws incomplete days dashed with a note in the tooltip.
- **Totals** (`SearchConsoleTotals.From`) are computed from the daily rows: CTR = clicks / impressions, position is an
  impression-weighted average. It is not an average of averages.
- Returned lists may come from the cache, **callers must not modify them**.
- `TestConnectionAsync` uses its own temporary client (`CreateClient`, disposed via `using`), so an unsaved key does
  not replace the shared client. It sends a 7-day query with one row, without the cache. It ignores `IsEnabled`.

### API client

`GoogleSearchConsoleClientProvider` (tenant singleton) keeps one `SearchConsoleService` per SHA-256 fingerprint of the
key, so the OAuth token is reused as well. A new client is created only after the key changes; creation is guarded by a
`SemaphoreSlim`, and the client and fingerprint live in one immutable record. A replaced client is not disposed
(running requests may still use it); the current one is disposed when the tenant shuts down. Credentials are loaded
through `CredentialFactory.FromJson<ServiceAccountCredential>` with the `webmasters.readonly` scope: only a service
account key is accepted. `ApplicationName` is `PV.GoogleSearchConsoleModule`. `GetWriteClientAsync` returns a separately
cached client with the `webmasters` (write) scope; only the sitemap submission uses it (Indexing feature, explicitly
allowed in the settings), all other calls stay read-only.

### Generic query (`QueryRowsAsync`)

`SearchConsoleQuery` describes the period, dimensions (`SearchConsoleDimensions`; their order = the order in
`SearchConsoleRow.Keys`), filters (`SearchConsoleFilter`: `Equals`, `NotEquals`, `Contains`, `NotContains`,
`IncludingRegex`, `ExcludingRegex`; all in one AND group), search type, data state (`Final`/`All`) and `MaxRows`.

- The API returns at most 25,000 rows per call (`ApiPageSize`). With a larger `MaxRows` the service loads further
  pages through `startRow` as long as the API returns full pages. `MaxRows` is clamped to 1–100,000 (`MaxRowsLimit`).
- Rows without the expected number of keys are skipped.
- `QueryAsync` returns `SearchConsoleQueryResult`: the rows, `FirstIncompleteDate` (API metadata, only with
  `dataState = all`) and `IsTruncated` (the API returned as many rows as `MaxRows` allowed). `QueryRowsAsync`
  returns only the rows.
- The whole result is cached (section 5); the returned list must not be modified.
- In a filter, `Operator` maps to the property `ApiDimensionFilter.Operator__` (the client library renamed the keyword).

### Period comparison

`SearchConsoleDateRange.PreviousPeriod()` (a period of the same length right before) and `YearAgo()` (one year
earlier). `SearchConsoleComparison.Compare(current, previous)` pairs rows by their dimension values (case-sensitive)
and returns `SearchConsoleRowComparison` with `IsNew`, `IsLost`, `ClicksChange`, `ImpressionsChange` and
`PositionChange` (positive = improvement). `TopDeclines`, `TopGains` (only rows present in both periods), `TopNew`
and `TopLost` pick the tables of the Comparison tab. `SearchConsoleDateRange.StartsBeforeRetention` reports a period
older than 16 months.

## 4a. Analyses (`ISearchConsoleAnalysisService`)

`GetOpportunitiesAsync(options)` loads the top 5,000 queries and 5,000 pages concurrently (`QueryRowsAsync`) and
computes:

| Analysis | Rule (`SearchConsoleOpportunityAnalyzer`) | Order |
| --- | --- | --- |
| Striking distance queries | position ≥ 8 and < 21, impressions ≥ 20 | potential = impressions × expected CTR at position 3 − clicks |
| Low CTR for the position | page, position ≤ 10.5, impressions ≥ 20, CTR < 50 % of expected | lost clicks = impressions × expected CTR − clicks |

Both return at most 50 rows. The thresholds are analyzer constants. The expected CTR (`SearchConsoleCtrCurve`) is a
table for positions 1–20 from public CTR studies with linear interpolation, 0.3 % beyond position 20. It is only
indicative.

The service loads the settings first (the settings service caches them per request) and only then starts the parallel
queries, so the concurrent branches do not touch the YesSql session. For types without queries it returns
`IsSupported = false` without calling the API.

`GetComparisonAsync(options, mode)` compares the current period with the previous one (`PreviousPeriod`) or with
the same period a year earlier (`YearOverYear`), always with final data (fresh data would put the current period at a
disadvantage). For both periods it concurrently loads the daily rows (totals via `SearchConsoleTotals.From`), 5,000
pages and, for types with queries, 5,000 queries. It returns the totals, 20 rows each of query and page declines and
gains, new and lost queries, `ComparisonStartsBeforeRetention` and `IsTruncated` (some list was truncated, so
"new" and "lost" items may not really be new or lost).

`GetDetailAsync(options, kind, key)` adds a `page` or `query` filter with the `equals` operator to the option
filters and concurrently loads the daily rows (totals, chart, `FirstIncompleteDate`) and 250 related rows: the
`query` dimension for a page, the `page` dimension for a query. A query detail for types without queries returns
`IsSupported = false` without calling the API; a page detail then shows only the totals and the trend.

`GetCannibalizationAsync(options)` loads up to 50,000 `query` × `page` combinations (two API pages) and
`SearchConsoleCannibalizationAnalyzer.Find` evaluates them:

- page rows with a fragment (`…#section`, expanded links in the results) are merged with the page without the
  fragment (impression-weighted position); otherwise one page would look like several competing ones,
- a query needs at least 20 impressions and at least two pages with an impression share ≥ 10 % (`DefaultMinShare`),
- results are sorted by `SplitImpressions` (impressions outside the strongest page), 50 queries are returned; pages
  below the threshold are only counted (`OtherPages`).

`GetPageSummaryAsync(options, pageRegex)` adds a `page` filter with `includingRegex` and concurrently loads the daily
rows of the current and the previous period (`PreviousPeriod`, totals via `SearchConsoleTotals.From`), up to 20
address variants (sorted by impressions, the first is `MainPage`) and, for types with queries, the 10 top queries.
It also sets `IsStrikingDistance` and `IsLowCtr` using the same thresholds as `SearchConsoleOpportunityAnalyzer`,
but for the whole page (all variants together).

## 5. Cache

`GoogleSearchConsoleCache` (tenant singleton over `IMemoryCache`):

- key `PV.GoogleSearchConsoleModule:{tenant}:{siteUrl}:{from}:{to}:{type}:{data state}:{maxRows}:{dimensions}[:{filters}]`
  (`SearchConsoleQuery.GetCacheKey`; filter expressions are length-prefixed, so keys cannot overlap). It contains the
  actual dates, so data is reloaded after the period shifts (at midnight Pacific time),
- lifetime 1 hour (`GoogleSearchConsoleCache.Expiration`); Search Console data changes roughly once a day,
- all entries are tied to one `CancellationTokenSource`; `Invalidate()` cancels and replaces it. The settings driver
  calls it after every valid save,
- the dashboard and the widgets share the same entries (the widget calls `GetDashboardDataAsync`),
- errors are not cached.

The cache lives only in process memory. On multiple servers each server has its own cache, and clearing it after a
save affects only the server that saved the settings.

## 6. Errors

The services neither log nor swallow errors. `ExecuteQueryAsync` converts them through
`GoogleSearchConsoleException.From`; logging and displaying them is up to the caller (controller, driver, widget):

| `GoogleSearchConsoleErrorKind` | Source |
| --- | --- |
| `NotConfigured` | connection test without a property or key |
| `InvalidCredentials` | the key cannot be loaded, `TokenResponseException`, HTTP 401 |
| `ApiNotEnabled` | reason `accessNotConfigured` (the API is not enabled in the Google Cloud project) |
| `PermissionDenied` | HTTP 403, 404 (the service account has no access to the property, or the property does not exist) |
| `QuotaExceeded` | reasons `rateLimitExceeded`, `userRateLimitExceeded`, `quotaExceeded`, `dailyLimitExceeded`, HTTP 429 |
| `Unavailable` | HTTP 500, 502, 503, 504, network errors and timeouts |
| `Unknown` | everything else |

`IGoogleSearchConsoleErrorLocalizer.GetMessage` turns the kind into a localized message (plain text for JSON, the widget
and notifications; `IHtmlLocalizer` HTML-encodes arguments). The controller logs expected errors as Warning and
unexpected ones as Error.

## 7. Administration

### Dashboard (`AdminController`)

| Action | Description |
| --- | --- |
| `Index(request)` | dashboard; `days` outside 7–480 is ignored and the period from the settings is used, an unknown `type` = web, `brand` = `all`/`brand`/`nonbrand`, `fresh` = fresh data. Module not configured → message with a link to the settings. |
| `Opportunities(request)` | Opportunities tab (section 4a), parameters as for `Index` |
| `Comparison(request)` | Comparison tab (section 4a), plus `compare` = `previous`/`yoy`; `fresh` is ignored |
| `Cannibalization(request)` | Cannibalization tab (section 4a), parameters as for `Index` |
| `Detail(request)` | page (`page`) or query (`query`; page takes priority) detail, at most 2,048 characters; without a value it redirects to `Index` |
| `GetDashboardData(request)` | overview data as JSON; invalid `days` → 400, API error → `{ error }` |
| `TestConnection(model)` | POST with antiforgery; tests the **posted** (unsaved) values, an empty key field = the stored key. Returns `{ success, message }`. |
| `Settings()` | redirect to `/Admin/Settings/googlesearchconsole` |

URL parameters are bound by `SearchConsoleReportRequest` (`[FromQuery]`) and `ToOptions()` turns them into valid
options.

The pages share `RenderAsync` (permission, configuration, errors to `ViewBag.Error`) and the `_Toolbar` partial
with the shared tabs and a GET form.

**Shared row of tabs** (`Views/Shared/_SectionTabs.cshtml`, model `SearchConsoleSectionTabsViewModel` with the active
`SearchConsoleSection` and optional filter route values) is on all admin pages of the module, right below `<h1>`:
Overview, Opportunities, Comparison, Cannibalization, then History, SEO audit, Indexing, Page speed and SEO tasks (same
order as the menu). The other sections are shown only with their feature enabled
(`IShellFeaturesManager.GetEnabledFeaturesAsync`, Id from `…Constants.FeatureId`). Permissions are not checked, because
all sections require the same `ViewGoogleSearchConsole`. The filter is carried only to the first four tabs (from
`_Toolbar`). On pages without a configured connection the row is rendered on its own, without the filter. Details
(audit address, indexing, page speed) have their section active, the page and query detail has none. The second level
of tabs (`Indexing/_Tabs`, `PageSpeed/_Tabs`, the audit result cards) is below the page description. The brand select is shown only with `BrandRegex` filled in (the partial loads the settings
itself), fresh data everywhere except Comparison, the comparison mode only on Comparison. Tab links carry the period,
search type and brand; fresh data and the comparison mode only when the current page knows them (Comparison does not
know fresh data, the other pages do not know the comparison mode). Notices about the brand filter and fresh data are
rendered by `_FilterNotice`.

Queries and pages in the tables of the dashboard, opportunities, comparison, cannibalization and detail link to the
detail (`SearchConsoleToolbarViewModel.GetDetailRouteValues` keeps the period, type, brand and fresh data). The detail
has no active tab; the filter carries the page or query in a hidden field. The chart (`_OverviewChart`) is shared by
the dashboard and the detail; only one may be on a page (fixed canvas id). The period select offers 7, 28, 90, 180, 365
and 480 days, plus the current period if it is not among them (e.g. from the settings).

The dashboard is the `Index` action of the `Admin` controller in the `PV.GoogleSearchConsoleModule` area. Links are
always built through `Url.Action` with `area` (works with a tenant prefix and a changed `AdminUrlPrefix`).

Chart data is embedded in the template as `<script type="application/json" data-gsc-chart-data>` (`JsonSerializer`
encodes `<`, `>` and `&`). Data labels are formatted on the server according to the user's culture; `dashboard.js` only
renders them.

### Connection test on the settings page

`settings.js` posts the `FormData` of the settings page form. Editor fields carry the driver prefix
(`GoogleSearchConsoleSettings.SiteUrl`); the button holds it in `data-prefix` and the script strips it before sending;
fields of other parts of the page are not sent. The controller then binds `GoogleSearchConsoleSettingsViewModel`
without a prefix. The result is shown as a toast with the same markup TheAdmin uses for `INotifier`.

### Admin Dashboard widget

- Content type `GoogleSearchConsoleWidget` (stereotype `DashboardWidget`, `Securable`) with the part
  `GoogleSearchConsoleWidgetPart` (`Kind`, `Days`). It is created by `GoogleSearchConsoleWidgetMigrations`;
  `DashboardPart` (position, size) is attached by AdminDashboard itself.
- `GoogleSearchConsoleWidgetPartDisplayDriver` renders only in the `DetailAdmin` display type and only with
  `ViewGoogleSearchConsole`. Without configuration or on an API error it shows a message instead of data. Only users
  with `ManageGoogleSearchConsole` get the link to the settings.
- Kinds (`GoogleSearchConsoleWidgetKind`): `Overview`, `TopQueries`, `TopPages`, `TopCountries`, `Devices` take their
  data from `GetDashboardDataAsync(days)`; tables show the first 8 rows. `PageSpeed` (5) takes the measured pages from
  `PageSpeedQueryService.GetOverviewAsync` (the service optionally from `RequestServices`; without the PageSpeed
  feature a message), needs neither the Search Console configuration nor a period; the editor offers it only with the
  feature enabled (`PageSpeedAvailable`) or when it is already stored. Its button leads to the page speed overview.
  `SeoTasks` (6) takes the state, counts and the 5 open tasks with the largest impact from `SeoTaskService` (optionally
  from `RequestServices`; without the SeoTasks feature a message); the driver prepares the names with `SeoTaskTexts`
  into `SeoTaskWidgetRow`, because the template must not inject `SeoTaskTexts` (it would fail without the feature). The
  editor offers it only with the feature enabled (`SeoTasksAvailable`); its button leads to the SEO tasks. The task
  table has its own `.gsc-widget-tasks` class.
- Period: `null` (from the settings) or 7, 28, 90, 180, 365 days (`DayOptions`). Any other stored value is treated as `null`.
- The "Google Search Console overview" button opens the dashboard with the same period (`Index?days=`).
- The widget frame has no container padding: do not use `.row` (negative margins → horizontal scrollbar); tables use
  `table-layout: fixed` and narrow numeric columns (`.gsc-widget-table`).
- Roles without `ManageAdminDashboard` also need permission to view content of the "Google Search Console" type (the
  type is `Securable`).

### Content editor panel (`ContentPanel` feature)

- `GoogleSearchConsoleContentDisplayDriver` (`ContentDisplayDriver`, registered as `IContentDisplayDriver`) adds the
  placeholder shape `GoogleSearchConsoleContentPanel` to the editor. Only for the main item (empty
  `HtmlFieldPrefix`), with an Id (not while creating), with `ViewGoogleSearchConsole`, for types with `AutoroutePart`
  and only when the module is configured.
- Placement: a type with `SeoMetaPart` → the "Google Search Console" card in the SEO tab
  (`Parts#SEO;50%Google Search Console;90`), otherwise `Parts:after` with its own frame (`InCard`).
- `content-panel.js` loads the content only when the panel becomes visible (`IntersectionObserver`, e.g. after
  switching to the SEO tab) from `ContentPanelController.Index(contentItemId)` (admin route
  `/Admin/PV.GoogleSearchConsoleModule/ContentPanel/Index`). The response is an HTML fragment the script inserts via
  `innerHTML`; Razor has encoded the texts in it. Opening the editor therefore neither waits for Google nor uses quota.
- The controller checks `ViewGoogleSearchConsole` and the configuration, loads the **published** version (Google knows
  only that one; without it the state is `NotPublished` without an API call) and turns it into an address
  (`ContentPageAddressResolver`):
  - the path from `ContentItemMetadata.DisplayRouteValues` via `Url.RouteUrl` (Autoroute turns it into its path,
    including the tenant prefix); an item whose display route is `ISite.HomeRoute` has the path `{PathBase}/`,
  - the host: for a URL-prefix property from the property, for a domain property from the site base URL
    (`ISite.BaseUrl`), otherwise from the request; when the host does not belong to the domain (e.g. `localhost`),
    pages of the domain and all its subdomains are matched,
  - `SearchConsolePageAddress.BuildPageRegex` builds an RE2 expression for all address variants: `http`/`https`,
    with and without `www`, with and without a trailing slash, with a query or a fragment. Metacharacters are escaped
    by a custom function, because `Regex.Escape` also escapes spaces, which RE2 rejects.
- Data: `GetPageSummaryAsync` with default options (period from the settings, web, final data, no brand filter).
- With the SEO audit feature enabled, the panel adds the findings of the address from the latest evaluated run
  (`SearchConsoleContentPanelAudit`): it takes the audit services optionally from `RequestServices` (without the
  feature they are not registered) and looks the page up as the address path on the host of the audit start address,
  then as the address itself. An error while reading the findings is only logged; the Search Console data is still
  shown.
- With the Indexing feature enabled, the panel shows the indexing status of the item (`SearchConsoleContentPanelData.Indexing`,
  `IndexingQueryService` optionally from `RequestServices`, looked up by `ContentItemId`) through the shared partial
  `_IndexingStatus` with `ViewData["NewWindow"] = true`. An error is only logged.
- With the PageSpeed feature enabled, the panel shows the speed when the item address is among the measured pages
  (`SearchConsoleContentPanelData.PageSpeed`, `PageSpeedQueryService.FindByUrlAsync`: compared by `MatchKey`, i.e. the
  host without `www.`, the path without percent-encoding and trailing slash, and the query, regardless of the scheme
  and letter case) through the shared partial `_PageSpeedStatus` with `ViewData["NewWindow"] = true`. An error is only
  logged.
- Links from the panel (page detail, query detail, dashboard) open in a new window so that unsaved changes in the
  editor are not lost.

### SEO audit (`Audit` feature)

A custom crawler that walks through the website like a search engine crawler, stores the status and SEO data of
every page and evaluates rules over them (findings with a severity and a score). It does not depend on the Search
Console API (it works even without a configured module).

**Settings** (`SeoAuditSettings` in site settings, editor `SeoAuditSettingsDisplayDriver` in the same
`googlesearchconsole` group as the connection, shape `SeoAuditSettings_Edit` in `Content:10`, Manage permission):

| Property | Default | Range / meaning |
| --- | --- | --- |
| `StartUrl` | `null` | absolute `http(s)` URL; empty = `ISite.BaseUrl` (`SeoAuditRunner.ResolveStartUri`) |
| `UseSitemap`, `SitemapUrl` | `true`, `null` | sitemap from the settings, otherwise from robots.txt, otherwise `/sitemap.xml` |
| `FollowLinks` | `true` | follow links from the HTML |
| `MaxPages` | 500 | 10–5,000 |
| `MaxDepth` | 10 | 0–50 (click depth from the start page) |
| `DelayMs` | 500 | 100–10,000; max(DelayMs, Crawl-delay from robots.txt capped at 10 s) is used |
| `ScheduleDays` | 0 | 0 = manually only, otherwise 1–30 days |
| `KeepRuns` | 5 | 1–20 kept runs |

**Data** (YesSql documents, migration `SeoAuditMigrations`):

- `SeoAuditRun` – one run: `RunId`, `Status` (`Running`, `Completed`, `Cancelled`, `Failed`, `Interrupted`),
  `Trigger` (`Manual`, `Scheduled`), who and when, start URL, robots.txt status, number of sitemap addresses, summary
  counts, `LimitReached`, `Error` and the evaluation summary (`AnalyzedUtc`, `Score`, `Errors`, `Warnings`, `Notices`,
  `RuleCounts` = number of pages per rule). Index `SeoAuditRunIndex` (`RunId`, `Status`, `StartedUtc`).
  The `Id` property (document Id) is required: YesSql does not track objects after `SaveChangesAsync`, and a run
  without an Id would be inserted as a new document on the next `SaveAsync`. Copies left by a version without the Id
  are deleted by `MarkInterruptedRunsAsync` (the newest one is kept).
- `SeoAuditPage` – one address of a run: source (`Start`, `Link`, `Sitemap`, `Redirect`), depth (-1 = only from the
  sitemap), `FoundOn`, `InSitemap`, `BlockedByRobots`, status, redirect chain (`SeoAuditRedirect`), final URL and
  status, content type, response time, size, and for HTML: title, meta description, meta robots, `X-Robots-Tag`,
  canonical, language, H1, heading levels, images (without `alt`), word count, hreflang, JSON-LD blocks, internal and
  external links, insecure resources on an HTTPS page. Index `SeoAuditPageIndex` (`RunId`, `Url` ≤ 2,048,
  `StatusCode`, `Depth`, `BlockedByRobots`, `IsHtml`) with the index `IDX_SeoAuditPage_RunId`. The evaluation adds
  `Inlinks` (number of crawled pages linking to the address), `Issues` (`SeoAuditIssue`: `RuleId`, non-localized
  `Detail`, `Related` address; at most one finding per rule) and `Score`. `Id` is the document Id (filled by YesSql).
- `SeoAuditIssueIndex` (`RunId`, `RuleId`, index `IDX_SeoAuditIssue_RunId`) maps every finding of a page to a row
  (a MapIndex with several rows per document); it serves the list of pages with a rule finding. It is added by
  migration 2 (`UpdateFrom1Async`).
- Old runs (above `KeepRuns`) are deleted by `SeoAuditRunner.DeleteOldRunsAsync` together with their pages (in batches
  of 500).

**Crawler** (`Audit/Services/`):

- `SeoAuditCrawler` – BFS from the start address, then the sitemap phase (addresses the crawl did not find). Only the
  same site (`SeoAuditUrl.IsSameSite`: the same host regardless of `www` and scheme, the same port), without
  fragments, without files by extension (`IsAsset`). User-Agent `PVSeoAudit/3.0.2 (Orchard Core SEO audit)`, robots.txt
  group `PVSeoAudit`.
- Redirects are followed manually (`AllowAutoRedirect = false`, at most 10); a target on the same site is queued with
  the `Redirect` source. HTML is read up to 5 MB, encoding from the header. Errors are stored as the texts `Timeout`,
  `Too many redirects`, `Invalid redirect location` (the view translates them).
- `RobotsTxtRules` – RFC 9309: group by User-Agent (otherwise `*`), the longest match wins, `Allow` wins a tie,
  wildcards `*` and `$`, `Crawl-delay`, `Sitemap`. An unsuccessful response or a network error = everything allowed
  (RFC 9309 recommends disallowing on 5xx; the audit is a diagnostic tool, so it crawls on and reports the state in
  the results).
- `SitemapParser` – `urlset` and `sitemapindex` (at most 20 files, `MaxPages × 2` addresses), `DtdProcessing.Prohibit`.
- `SeoAuditHtmlParser` – AngleSharp 1.11.4 (the same version as HtmlSanitizer in Orchard Core); limits: 500 internal
  and 200 external links, 10 JSON-LD blocks of 50,000 characters, 200 headings, texts of 1,000 characters.
- HttpClient `PV.GoogleSearchConsoleModule.Audit` (timeout 30 s, decompression, `PooledConnectionLifetime` 5 min).

**Rule evaluation** (`SeoAuditAnalysisService` + the pure `SeoAuditAnalyzer`):

- Started by `SeoAuditRunner` after a completed or cancelled run, and by the `Analyze` action (re-evaluating stored
  pages, e.g. of older runs or after a rule update). A failed evaluation does not change the run; it is only logged.
- Two passes of 200 pages so that whole pages are not held in memory: `Collect` records data across pages (address
  status, link counts, titles and descriptions of indexable pages, hreflang) and the document Ids; `Analyze` then loads
  the pages by Id, writes the findings and the score and saves the pages.
- The rule catalog is `SeoAuditRules` (Id, area `SeoAuditCategory`, severity `SeoAuditSeverity`, thresholds). The Ids
  are stored in the results, do not change them; the severity and the area can change without touching the data.
  Names, recommendations and readable details come from `SeoAuditRuleTexts` (localization).
- Areas and rules: **technical** (4xx, 5xx, not loaded, broken / chained / temporary redirect, links to broken and
  redirected addresses, canonical broken or elsewhere, noindex, sitemap vs. noindex / canonical / status / robots.txt,
  mixed content, response over 2 s, hreflang without a self-reference, without a return link and to a broken
  address), **title and description** (missing, length 30–60 and 70–160 characters, duplicates), **structure** (H1
  missing / multiple, skipped heading level, images without `alt`, fewer than 200 words, missing `lang`),
  **structured data** (invalid JSON; required and recommended properties of common Google types per
  `SeoAuditStructuredData`, including `@graph` and nested objects; "at least N of" rules in `_minimumOf`, e.g.
  `SoftwareApplication` / `WebApplication` / `MobileApplication` need at least two of `offers`, `aggregateRating`,
  `applicationCategory`, `operatingSystem`, reported as `Type.(a / b / …) ≥ N`; blocks truncated by the parser are
  skipped),
  **links** (orphan = a page only from the sitemap without a link from crawled pages, depth over 3, a page without
  internal links).
- Content rules (title, description, structure, orphans, depth) are evaluated only for indexable pages (HTML 200
  without `noindex` and with a self-referencing canonical). Link, canonical and hreflang targets are judged only
  among crawled addresses.
- Page score = 100 − 25 per error − 8 per warning − 2 per notice (at least 0); pages blocked in robots.txt are not
  scored. The site score is the average score of the scored pages.

**Background run:**

- `SeoAuditCoordinator` (tenant singleton) makes sure only one audit runs and holds the live state (processed,
  queued, current URL, cancellation request) for the `Progress` endpoint.
- `SeoAuditLauncher.TryStart` starts `SeoAuditRunner.RunAsync` in `Task.Run` under `ExecutionContext.SuppressFlow()`
  in its **own tenant scope** (`IShellHost.GetScopeAsync` + `UsingAsync`). Orchard Core background tasks run
  sequentially within a tenant; a long crawl would block them otherwise.
- `SeoAuditRunner` saves pages continuously (`SaveChangesAsync` and `Detach` every 25), writes the summary and the
  status at the end; cancelled by the user = `Cancelled`, application shutdown = `Interrupted`, exception = `Failed`.
- `SeoAuditBackgroundTask` (every 15 min) marks runs in the `Running` state that are not running in the process
  (restart) as `Interrupted` and, with `ScheduleDays > 0`, starts a scheduled audit when the last one is older.

**Administration** – `AuditController` (`[Admin]`, `Audit` feature), menu **Tools → Analytics → Google Search
Console → SEO audit** (`SeoAuditAdminMenu` uses `IStringLocalizer<AdminMenu>` so that the items merge):

| Action | Description |
| --- | --- |
| `Index` | settings summary, live progress, list of runs (View) |
| `Run(runId, tab, filter, q, p)` | run results: score and finding counts; `tab=issues` rule summary by area (default for an evaluated run), `tab=pages` addresses with the `SeoAuditPageFilter` filter, URL search and paging by 50 (`p`, not `page` – it collides with Razor `@page`) |
| `Issue(runId, rule, q, p)` | pages with a rule finding (via `SeoAuditIssueIndex`), detail and related address, search, paging |
| `Detail(runId, url)` | address detail: findings with recommendations, response and redirects, page data, hreflang, links, JSON-LD |
| `Analyze(runId)` | POST with antiforgery, Manage; re-evaluates the stored pages (not for a running audit), synchronously in the request |
| `Export(runId, rule)` | CSV of findings (one row per finding; with `rule` only the findings of that rule), View |
| `Start` | POST with antiforgery, Manage; starts a manual audit |
| `Cancel` | POST with antiforgery, Manage; requests a stop |
| `Progress` | JSON `{ running, processed, queued, currentUrl, … }` for `audit.js` |

`audit.js` polls `Progress` every 3 s, builds the text from `data-template` and reloads the page when the audit ends.

- **Comparison with the previous run:** `Run` loads `GetPreviousAnalyzedRunAsync` (the latest evaluated run with an
  earlier start, regardless of the start address) and shows the change of the score and counts, a change column for
  the rules (`new` = previously 0) and the rules resolved since the previous run. Only counts are compared
  (`RuleCounts`), not individual pages.
- **CSV** (`SeoAuditCsvExporter`): semicolon separator, UTF-8 with BOM (Excel with a Czech locale), CRLF. Values
  starting with `=`, `+`, `-`, `@`, a tab or CR get an apostrophe (protection against formula injection). Pages are
  read in batches of 200 (`SeoAuditQueryService.ForEachPageBatchAsync`), the file is built in memory.
- **Link to the editor** (`SeoAuditContentLocator`, scoped, per-request cache): the address must belong to this site
  (the request host or `ISite.BaseUrl`, with or without `www`), the tenant prefix (`PathBase`) is removed, the root
  maps via `ISite.HomeRoute["contentItemId"]`, other paths via `IAutorouteEntries.TryGetEntryByPathAsync` (from
  `OrchardCore.ContentManagement.Abstractions`; the service exists only with OrchardCore.Autoroute enabled, so it is
  taken optionally from `RequestServices`). The button leads to `OrchardCore.Contents/Admin/Edit` in a new window; the
  editor checks the edit permission.

### Indexing (`Indexing` feature)

Continuous check of the published pages through the URL Inspection API (`urlInspection.index.inspect`, the
`webmasters.readonly` scope, the same client as Search Analytics). The module only reads and never requests indexing;
the only exception is the optional sitemap submission (see Sitemaps below).

**Settings** (`IndexingSettings` in site settings, editor `IndexingSettingsDisplayDriver` in the
`googlesearchconsole` group, shape `IndexingSettings_Edit` in `Content:15`, Manage permission):

| Property | Default | Range / meaning |
| --- | --- | --- |
| `AutoInspect` | `false` | inspect in the background; without it only manual runs |
| `DailyLimit` | 500 | 1–2,000 (`GoogleDailyQuota`, Google's limit per property and day) |
| `RecheckDays` | 30 | 1–180, re-inspection interval |
| `AllowSitemapSubmit` | `false` | allows the sitemap submission (`sitemaps.submit`, the `webmasters` scope, a service account with the Full permission) |

**Data** (YesSql, migrations `IndexingMigrations`):

- `IndexingPage` – one document per content item: `ContentItemId`, type, name, `Url`, `ContentChangedUtc` (max of
  `ModifiedUtc` and `PublishedUtc` of the published version), `Priority` (`New`, `Changed`, `Regular`),
  `LastInspectedUtc`, `LastError` (name of the `GoogleSearchConsoleErrorKind` for an error of this address only) and
  `Result` (`IndexingInspection`: verdict, `coverageState`, `indexingState`, `robotsTxtState`, `pageFetchState`,
  `crawledAs`, last crawl, Google and user canonical, sitemaps, referring URLs, rich results with error and warning
  counts, link to Search Console). Lists have at most 20 items. `Id` is the document Id (required by YesSql).
- `IndexingPageIndex` (`ContentItemId`, `Url`, `DisplayText`, `Priority`, `LastInspectedUtc`, `Verdict`,
  `CoverageState` (at most 150 characters, English from the API), `HasError`) with the database indexes
  `IDX_IndexingPage_Queue` (priority, last inspection) and `IDX_IndexingPage_ContentItemId`. The `LastInspectedUtc`
  column is not nullable: a page never inspected has `NeverInspected` (2000-01-01), so that the queue queries compare
  values only. Migration 2 (`UpdateFrom1Async`) added the `CoverageState` column; existing documents are re-indexed at
  the next synchronization (`IndexingState.IndexVersion < CurrentIndexVersion` → save all documents, then set
  `IndexVersion`). Increase `CurrentIndexVersion` with the next index change.
- `IndexingState` – a single document (no index, `Query<IndexingState>()`): quota day (`yyyy-MM-dd` in Pacific time),
  `QuotaUsed`, `QuotaBlockedUntilUtc`, `LastSyncUtc`, `LastRunUtc`, `LastError` (+ time).
- `IndexingSitemapReport` – a single document (no index): check time, `GoogleError`, `GoogleSitemaps`
  (`IndexingGoogleSitemap` from `sitemaps.list`: path, type, index, pending, submitted, downloaded, errors, warnings,
  total submitted addresses), `SiteSitemaps` (`IndexingSiteSitemap`: address, source `IndexingSitemapSource`, HTTP
  status, index, address count) and the comparison (counts, `Missing` as `IndexingSitemapPage`, `NotTracked`, both
  lists at most 500, addresses with a different host or scheme). No migration (a document without an index).

**Synchronization** (`IndexingPageSync`): `AutoroutePartIndex` (`Published`, no `ContainedContentItemId`, non-empty
path) + the home page from `ISite.HomeRoute["contentItemId"]`, data from `ContentItemIndex` (`Published`, `IsIn` in
batches of 500). `IndexingAddressBuilder` builds the address without an HTTP request: path = path of `ISite.BaseUrl`
(tenant prefix) + Autoroute path, home page `/`, host and scheme from the property (`SearchConsolePageAddress.Create`),
the result percent-encoded. Without the site base URL a URL-prefix property is enough; for `sc-domain:` it is the
`BaseUrlMissing` error. Address change → `New`, new publication after the last inspection → `Changed`, unpublished
item → the document is deleted. Documents are processed in two passes (Ids, then `GetAsync` in batches of 500)
because they are deleted during the pass.

**Inspections** (`IndexingInspector`):

- Queue: `Priority < Regular`, or `LastInspectedUtc` older than `RecheckDays`, or an error older than 1 day; ordered by
  priority and the oldest inspection.
- `IndexingBackgroundTask` (every 10 min, only with `AutoInspect`): synchronization at most once an hour, then
  `ceil(DailyLimit / 144)` inspections (`IndexingQuota.GetPerRunAllowance`), so that the limit is spread over the day.
- Manual `RunNow`: synchronization and up to 20 inspections (`ManualBatchSize`) even with automation off; `Inspect`
  of a single page. Both within the daily limit.
- Quota: the day in Pacific time (`SearchConsoleDateRange.DataTimeZone`), the counter in the state. A `QuotaExceeded`
  response blocks inspections until the next Pacific midnight (`GetNextReset`).
- Errors: `Unknown` (typically an address outside the property) is recorded on the page and the run continues;
  `InvalidCredentials`, `ApiNotEnabled`, `PermissionDenied`, `NotConfigured`, `Unavailable` stop the batch and are
  stored in the state (the overview shows them). A successful inspection clears the error in the state.
- A 500 ms pause between inspections (Google allows 600 per minute). The response language is fixed to `en-US` so that
  the coverage state can be translated in the `.po` file (`IndexingTexts.GetCoverageState`; an unknown state is shown
  in English).
- `IndexingCoordinator` (tenant singleton, `SemaphoreSlim`) alternates the background task and manual actions; the
  task does not wait, a manual action waits at most 30 s.

**Administration** – `IndexingController` (`[Admin]`, `Indexing` feature), menu **Tools → Analytics → Google Search
Console → Indexing** (`IndexingAdminMenu`, position 6):

| Action | Description |
| --- | --- |
| `Index(filter, q, reason, p)` | quota state and the last error, counts by status (`IndexingSummary`), groups by coverage state (`GetReasonsAsync`: index rows only, grouped in memory, not indexed first, then by count), list of pages with the `IndexingPageFilter` filter, reason filter (`CoverageState`), search in address and name and paging by 50 (View) |
| `Detail(contentItemId)` | the full result of the last inspection: status, `indexingState`, `robotsTxtState`, `pageFetchState`, `crawledAs`, user and Google canonical with a mismatch warning (`IndexingTexts.HasCanonicalMismatch`: Google canonical against the user canonical, without it against the page address; compared regardless of the letter case of the scheme and host and of a trailing slash), sitemaps, referring URLs, rich results; the inspect button only with Manage, configuration and remaining quota. Untracked item → 404 |
| `RunNow` | POST with antiforgery, Manage; synchronization and an inspection batch |
| `Sync` | POST with antiforgery, Manage; synchronization only |
| `Inspect(contentItemId, filter, q, reason, p, toDetail)` | POST with antiforgery, Manage; inspection of one page, back to the same filter or to the detail (`toDetail`) |
| `Sitemaps` | Sitemaps tab: report of the last check (View, `IndexingSitemapsViewModel`) |
| `RefreshSitemaps` | POST with antiforgery, Manage; sitemap check |
| `SubmitSitemap(url)` | POST with antiforgery, Manage; sitemap submission (only with `AllowSitemapSubmit`) |

The Pages / Sitemaps tabs are rendered by `Views/Indexing/_Tabs.cshtml` (model = name of the active action).

**Sitemaps** (`IndexingSitemapService`, scoped):

- The check (`RefreshNowAsync` manually, `RunScheduledAsync` from `IndexingBackgroundTask` once per `RefreshInterval`
  = 1 day, only with `AutoInspect`) runs under `IndexingCoordinator`. It does not use the URL Inspection API quota.
- Search Console: `sitemaps.list` (read-only client); an error is stored in `GoogleError` and the website check
  continues.
- Website: the home page address from `IndexingAddressBuilder` (without it `BaseUrlMissing`). Sitemap sources:
  `Sitemap:` lines in `/robots.txt` at the host root (OrchardCore.Sitemaps lists its sitemaps there), Search Console
  sitemaps on the same host, and without a robots.txt entry `sitemap.xml` next to the home page (tenant prefix).
  Sitemap indexes are expanded; at most 50 files and 100,000 addresses (`LimitReached`). `.gz` files are decompressed.
  `SitemapParser` and `RobotsTxtRules` are shared with the SEO audit (no dependency on the Audit feature). Named HTTP
  client `IndexingSitemapService.HttpClientName` (timeout 30 s, redirects allowed, decompression).
- Comparison with the tracked pages from `IndexingPageIndex` only (`QueryIndex`). Key = path without percent-encoding
  and trailing slash + query, case-insensitive; scheme and host are not compared, addresses with a different host or
  scheme than the home page are counted separately.
- Submission (`SubmitAsync`): only with `AllowSitemapSubmit`, only an address from the last report (a website sitemap
  that does not come from an index, or an already submitted sitemap), `sitemaps.submit` through `GetWriteClientAsync`;
  then the Search Console list is refreshed. `PermissionDenied` has its own message (Full permission).

The indexing status of one page is rendered by the shared partial `Views/Shared/_IndexingStatus.cshtml` (model
`IndexingPage`, `@inject IndexingTexts`, so it may be rendered only with the feature enabled). It is used by the content
editor panel and the SEO audit address detail (`Views/Audit/Detail.cshtml`: the service optionally from
`Context.RequestServices`, only when `SeoAuditContentLocator` finds the item). The indexing overview links from the page
name to `Detail`.

### Page speed (`PageSpeed` feature)

Measures selected pages with the PageSpeed Insights API v5 (`GET https://www.googleapis.com/pagespeedonline/v5/runPagespeed`,
`strategy=MOBILE|DESKTOP`, categories PERFORMANCE, ACCESSIBILITY, BEST_PRACTICES, SEO, `locale` = the default culture
of the site through the optional `ILocalizationService`, otherwise `en`). It uses neither the service account nor
Search Console; it only needs publicly available pages. The key goes in the `X-Goog-Api-Key` header, not in the URL
(so it does not end up in the HTTP client logs). Without a key the API is called anonymously with a very low limit.

**Settings** (`PageSpeedSettings` in site settings, editor `PageSpeedSettingsDisplayDriver` in the
`googlesearchconsole` group, shape `PageSpeedSettings_Edit` in `Content:20`, Manage permission):

| Property | Default | Range / meaning |
| --- | --- | --- |
| `ApiKey` | – | encrypted by `PageSpeedApiKeyProtector` (Data Protection, purpose `PV.GoogleSearchConsoleModule.PageSpeedApiKey`, prefix `protected:`); never returned to the form, an empty field keeps it, `RemoveApiKey` deletes it; at most 200 characters without spaces |
| `Pages` | – | lines `address` or `Name \| address`; a relative `/path` is added to `ISite.BaseUrl`; at most `MaxPages` = 20; empty = the home page (only with BaseUrl). Parser `PageSpeedPages.Parse` (validation in the driver with the line number) |
| `ScheduleDays` | 7 | 0 = manually only, otherwise 1–30 days |
| `KeepDays` | 400 | 30–730; older measurements are deleted after a run (batches via `Take`) |

**Data:** a `PageSpeedMeasurement` document per measurement (page × device), index `PageSpeedMeasurementIndex`
(`Url` 2048, `Strategy`, `MeasuredUtc`, `PerformanceScore` with -1 when missing, `HasError`), migration 1 with the
`IDX_PageSpeedMeasurement_Time` index. Stored are the four category scores (0–100), lab metrics (LCP, CLS, TBT, FCP,
Speed Index), CrUX data for the page (`loadingExperience`, only without `origin_fallback`) and for the website
(`originLoadingExperience`): p75 and the FAST/AVERAGE/SLOW category for LCP, INP, CLS (the API returns it ×100), FCP
and TTFB; and at most 10 opportunities (audits with `details.overallSavingsMs` > 0, sorted by the saving). A failed
measurement is stored as a record with `Error` (the `PageSpeedErrorKind` name) and `ErrorDetail`. The state of the
last run is the single `PageSpeedState` document.

**Run:**

- `PageSpeedRunner.RunAsync` measures all pages for mobile and desktop one by one with a 1 s pause; each measurement is
  saved immediately, so stopping or a restart does not lose finished results. The timeout of the HTTP client
  `PageSpeedClient.HttpClientName` is 120 s (Lighthouse typically runs 15–40 s).
- The `InvalidKey`, `ApiNotEnabled` and `QuotaExceeded` errors (`PageSpeedException.StopsRun`) end the run and are
  stored in `PageSpeedState.LastError` (the overview shows them); `PageFailed` (Lighthouse runtimeError),
  `Unavailable` (timeout, 5xx) and `Unknown` are recorded with the page and the run continues.
- After the measurements (only with an API key and if the run did not end on `InvalidKey`/`ApiNotEnabled`),
  `RefreshCruxAsync` loads the CrUX History API (`POST https://chromeuxreport.googleapis.com/v1/records:queryHistoryRecord`,
  `url` or `origin`, `formFactor` PHONE/DESKTOP, metrics LCP, INP, CLS, FCP, TTFB) for every page and every origin,
  both for mobile and desktop, with a 500 ms pause. The result (p75 per weekly 28-day period, 25 by default) goes to
  the single `PageSpeedCruxHistoryStore` document (a dictionary keyed by `PageSpeedCruxHistory.MakeKey`). Histories
  newer than `CruxRefreshInterval` (3 days) are skipped, histories of pages removed from the settings are deleted. A 404
  response = `NoData`. Key, API and quota errors end the loading and are stored in `PageSpeedState.CruxError` (the
  overview and detail show them); other errors are recorded with the history (older data stays) and retried on the
  next run. Errors are classified by the shared `PageSpeedClient.Classify`, texts by `PageSpeedTexts.GetCruxErrorMessage`.
- `PageSpeedCoordinator` (tenant singleton) holds the "only one measurement runs" lock, the live progress and
  cancellation. `PageSpeedLauncher` starts a manual run in a new shell scope (`IShellHost.GetScopeAsync`, `Task.Run`
  without `ExecutionContext` flow), the same as the SEO audit.
- `PageSpeedBackgroundTask` (`25 * * * *`) starts a run when `IsDueAsync`: the schedule is on and the configured number
  of days has passed since the last run (1 h tolerance). Without a previous run, the pages are measured within an hour
  after the feature is enabled.

**Administration** – `PageSpeedController` (`[Admin]`, `PageSpeed` feature), menu **Tools → Analytics → Google Search
Console → Page speed** (`PageSpeedAdminMenu`, position 7):

| Action | Description |
| --- | --- |
| `Index` | state of the last run and the schedule, progress of a running measurement, table of the pages from the settings with the last successful measurement for mobile and desktop (`PageSpeedQueryService.GetOverviewAsync`) (View) |
| `Compare(strategy)` | page comparison: the last successful measurement of each page, opportunities shared by at least two pages (by the audit `Id`, sorted by the number of pages and the largest saving) (View) |
| `Detail(url, strategy)` | lab test, CrUX of the page and the website, trend charts of CrUX (periods of the page and the website joined by date) and of the lab scores, opportunities and the history of the last 20 measurements; without a measurement an empty state (View) |
| `Progress` | JSON `{ running, done, total, currentUrl }` for `pagespeed.js` (View) |
| `Run` | POST with antiforgery, Manage; starts the measurement, without pages only a warning |
| `Cancel` | POST with antiforgery, Manage; stops after the current page |

Charts are drawn by `pagespeed-charts.js` (depends on Chart.js): every `<canvas data-gsc-pagespeed-chart="id">` has its
data in `<script type="application/json" id="id">` (`kind` line/bar, `unit` ms/cls/score, `labels`, `yMax`, `datasets`
with `threshold` for dashed threshold lines). The bar chart is horizontal and the script sets the container height by
the number of pages. The data is serialized by `JsonSerializer` (escapes `<`, `>`, `&`).

Assessment and formatting of the metrics is in `PageSpeedTexts` (Google's thresholds: LCP 2.5/4 s, INP 200/500 ms,
CLS 0.1/0.25, FCP 1.8/3 s, TTFB 0.8/1.8 s; TBT 200/600 ms per Lighthouse; score 90/50).

### SEO tasks (`SeoTasks` feature)

Combines the results of the other features into tasks. The sources are resolved with `IServiceProvider.GetService`
(`SeoAuditQueryService`, `SeoAuditRuleTexts`, `IndexingQueryService`, `PageSpeedQueryService`), so the feature has no
manifest dependency on Audit, Indexing or PageSpeed and a disabled source is simply skipped.

**Data:** a `SeoTask` document per problem × page (and × device for page speed), index `SeoTaskIndex` (`Key` 64,
`Source`, `Code` 100, `Severity`, `Status`, `Impact`, `Url` 2048, `PageTitle` 500, `FirstSeenUtc`), migration 1 with the
`IDX_SeoTask_Key` and `IDX_SeoTask_Status` indexes. The key is SHA-256 of `source|code|device|lower-case address`
(`SeoTaskScoring.MakeKey`). A single `SeoTaskState` document holds the recalculation time, the score and its parts, the
traffic flags, the score history (one point per day, at most 180) and the result of the last e-mail.

**Collecting** (`SeoTaskCollector.CollectAsync`):

| Source | Problems | Severity |
| --- | --- | --- |
| Audit | findings of the latest evaluated run (`ForEachPageBatchAsync`), code = rule `Id` | Error / Warning / Notice by rule |
| Indexing | `NotIndexed` (`indexing-not-indexed`) and `Failed` (`indexing-inspection-failed`) pages, in batches of 500 | Warning / Notice |
| PageSpeed | the latest successful measurement per page and device: visitors' CWV SLOW / AVERAGE (`speed-cwv-poor`, `speed-cwv-needs-improvement`); without visitor data a performance score < 50 / 50–89 (`speed-lab-poor`, `speed-lab-needs-improvement`) | Error / Warning, or Warning / Notice |

Traffic: `QueryRowsAsync` with the `page` dimension over `TrafficDays` = 28 days (at most 25,000 rows), matched with
`SeoTaskScoring.TrafficKey` (host without `www`, unescaped path without a trailing slash, query, lower case). Without
Search Console configured `null` (sorting by severity only); on `GoogleSearchConsoleException` the previous values of the
tasks are kept and `SeoTaskState.TrafficFailed` is set.

**Impact** = severity weight (Error 10, Warning 4, Notice 1) × (1 + log10(1 + impressions)) × 10, rounded
(`SeoTaskScoring.GetImpact`). **Score** (`Combine`) = weighted average of the available parts: audit 40 (score of the
latest evaluated run), indexing 30 (percentage of inspected pages in the index), speed 30 (average over pages and
devices: CWV FAST 100, AVERAGE 50, SLOW 0, otherwise the Lighthouse performance score). Missing parts are left out.

**Recalculation** (`SeoTaskService.RefreshAsync`, lock `SeoTaskCoordinator`; a manual recalculation waits at most 30 s,
otherwise the message "being recalculated right now"):

- only the sources collected in this recalculation are compared (`CollectedSources`); tasks of a disabled source stay unchanged,
- new problem → `Open`; problem of a `Resolved` task → `Open` (`Reopened = true` if a user resolved it); an `Open` task
  without its problem → `Resolved` with `AutoResolved = true`; `Ignored` keeps its status (only the problem data and traffic are updated),
- `Resolved` tasks without their problem older than `ResolvedRetention` (180 days) are deleted.

`SeoTaskBackgroundTask` (`45 * * * *`) recalculates when `RefreshInterval` (6 h) has passed since the last
recalculation, or when the weekly e-mail is due (then it sends the e-mail after the recalculation). The recalculation
does not start the audit, the indexing check or the measurement; it only reads their latest results.

**Settings** (`SeoTaskSettings` in site settings, editor `SeoTaskSettingsDisplayDriver` in the `googlesearchconsole`
group, shape `SeoTaskSettings_Edit` in `Content:25`, Manage permission): `WeeklyEmailEnabled`, `Recipients` (addresses
separated by a comma, semicolon or line, `ParseRecipients` via `MailAddress.TryCreate`, only a bare address with a dot in
the domain, at most `MaxRecipients` = 20; at least one when the e-mail is on), `DayOfWeek` (Monday by default).

**Weekly e-mail** (`SeoTaskReportService`): `IsDueAsync` = enabled, at least one recipient, the local time of the site
(`ILocalClock`) is the chosen day after `SendHour` (7:00) and at least 6 days have passed since the last attempt
(`SeoTaskState.LastEmailAttemptUtc`); even a failed attempt is therefore repeated only after a week (a manual sending
is not limited). `SendAsync` holds the `SeoTaskCoordinator` lock (both the recalculation and the sending save the
state), renders the texts in the default culture of the site (`CultureScope`, optional `ILocalizationService`) and builds
HTML with inline styles and `HtmlEncoder`. Content: the score and its parts, the score change against the history point
from 7 days ago, the numbers of open tasks, new open tasks of the last 7 days (`FirstSeenUtc`) and the 10 open tasks with
the largest impact, the traffic comparison `ISearchConsoleAnalysisService.GetComparisonAsync` (7 days, previous period,
5 pages with a drop in clicks; skipped without Search Console, an API error is only a note). The link to the admin is
built from `ISite.BaseUrl` and `AdminOptions.AdminUrlPrefix` (missing without BaseUrl). `IEmailService` is an optional
service (OrchardCore.Email); without it no e-mail is sent and the settings and the summary page say so. The result and
error are stored in `SeoTaskState.LastEmailUtc` and `LastEmailError`.

**Export** (`SeoTaskCsvExporter`): tasks matching the filter in batches of 500 sorted by impact; semicolon, UTF-8 with
BOM, dates as `yyyy-MM-dd HH:mm` (UTC), cells starting with `=`, `+`, `-`, `@` are neutralized with an apostrophe.

**Administration** – `SeoTasksController` (`[Admin]`, `SeoTasks` feature), menu **Tools → Analytics → Google Search
Console → SEO tasks** (`SeoTasksAdminMenu`, position 8):

| Action | Description |
| --- | --- |
| `Index(status, source, severity, q, p)` | score and its parts, score trend chart (`pagespeed-charts.js`), counts, filter (`status` = open / resolved / ignored / all), list of 50 per page sorted by `Impact` descending with links to the detail in the source feature (only when it is enabled) (View) |
| `Refresh` | POST with antiforgery, Manage; recalculation and a notification with the numbers of new, reopened and resolved tasks |
| `SetStatus(id, newStatus, …)` | POST with antiforgery, Manage; Open / Resolved / Ignored, stores who and when; returns with the same filter and page |
| `Export(status, source, severity, q)` | CSV of the tasks matching the filter (View) |
| `SendReport` | POST with antiforgery, Manage; sends the weekly summary right away (even with regular sending off), notification with the result |

### Metrics history (`History` feature)

Search Console keeps data for 16 months. The feature stores the daily site totals permanently so that longer periods can
be compared.

**Data:** a `SearchConsoleDailyMetric` document per day and property (`Property`, `Date`, `Clicks`, `Impressions`,
`Position`, `UpdatedUtc`), index `SearchConsoleDailyMetricIndex` (`Property` 255, `Date`), migration 1 with the
`IDX_SearchConsoleDailyMetric_Date` index. The property is `SiteUrl` from the settings; histories of different properties
are not mixed and the old one stays in the database after a property change. The state is a single
`SearchConsoleHistoryState` document (last success, attempt, error, property). Data is never deleted.

**Monthly snapshots:** a `SearchConsoleMonthlySnapshot` document per property, month and dimension (`page`, `query`) with
at most `MaxRows` (500) rows with the most clicks (`Key`, `Clicks`, `Impressions`, `Position`) and an `IsTruncated` flag;
index `SearchConsoleMonthlySnapshotIndex` (`Property`, `Month`, `Dimension`, migration 2 with the
`IDX_SearchConsoleMonthlySnapshot_Month` index). After the daily data, `SyncSnapshotsAsync` stores the missing snapshots
of finished months that lie entirely within the 16-month range and end no later than the last day with final data (the
first synchronization makes about 30 queries); each snapshot is saved right away. An API error during snapshots keeps
the daily data, stores `LastError` and the snapshots are completed next time.

**Synchronization** (`SearchConsoleHistoryService.SyncAsync`, lock `SearchConsoleHistoryCoordinator`, a manual one waits
at most 30 s): one `QueryRowsAsync` query with the `date` dimension, Web type, `dataState = final`, ending at
`SearchConsoleDateRange.ForLastDays(1).End` (today − 3 days). Without stored data it starts `BackfillMonths` (16) months
back, otherwise `RefreshDays` (7) days before the last stored day; existing days are overwritten. An API error is stored
as a localized message (`IGoogleSearchConsoleErrorLocalizer`) in `LastError`. `HistoryBackgroundTask` (`20 * * * *`)
synchronizes when Search Console is configured and `SyncInterval` (20 h) has passed since the last attempt, or the
property changed.

**Sums** (`Aggregate`): by month or year, sum of clicks and impressions, CTR = clicks / impressions, position weighted by
impressions; `IsPartial` when the period does not have data for all days.

**Administration** – `HistoryController` (`[Admin]`, `History` feature), menu **Tools → Analytics → Google Search
Console → History** (`HistoryAdminMenu`, position 4.5):

| Action | Description |
| --- | --- |
| `Index(dimension, month, compare)` | stored range, state, years and months with the year-over-year change, monthly charts of clicks and impressions (`pagespeed-charts.js`, unit `count`), comparison of the snapshots of two months (`yyyy-MM`; by default the newest and the same month a year earlier, otherwise the previous stored one; 50 rows by clicks in the main month) (View) |
| `Sync` | POST with antiforgery, Manage; loads the new days right away, notification with the count |

**Period comparison:** `AdminController.Comparison` calls `ApplyHistoryAsync` after loading the data. When the compared
period starts more than 16 months ago (`ComparisonStartsBeforeRetention`), the type is Web, without the brand filter and
the History feature is enabled (the service optionally from `RequestServices`), it replaces `Previous` with the sum of
the stored days (`TryGetTotalsAsync`, only when all days of the period are stored; position weighted by impressions)
and sets `PreviousFromHistory` (a blue message instead of the warning). The tables of queries and pages do not change.

### Country and device names

Search Console returns devices as `DESKTOP`/`MOBILE`/`TABLET` and countries as lowercase ISO 3166-1 alpha-3 codes
(`cze`). `SearchConsoleDisplayNames` (scoped):

- `GetDeviceName` translates devices through `.po`,
- `GetCountry` converts the code via `RegionInfo` to the English name and the alpha-2 code (the dictionary is built
  once from the .NET specific cultures). An unknown code is returned in uppercase.

.NET cannot translate a country name into the user's language (`RegionInfo.DisplayName` follows the system language).
The template therefore renders `<span data-gsc-region="CZ">Czechia</span>` and `region-names.js` replaces the text via
`Intl.DisplayNames` according to `<html lang>`. Without JavaScript the English name stays.

## 8. Scripts, styles and Resource Manager

| Resource | File | Dependency |
| --- | --- | --- |
| `PV.GoogleSearchConsoleModule.ChartJs` | `lib/chart.js/chart.umd.min.js` (4.4.7); jsDelivr CDN with SRI only with "Use CDN" | – |
| `PV.GoogleSearchConsoleModule.Dashboard` | `js/dashboard.js` | ChartJs |
| `PV.GoogleSearchConsoleModule.Settings` | `js/settings.js` | – |
| `PV.GoogleSearchConsoleModule.RegionNames` | `js/region-names.js` | – |
| `PV.GoogleSearchConsoleModule.ContentPanel` | `js/content-panel.js` | – |
| `PV.GoogleSearchConsoleModule.Audit` | `js/audit.js` | – |
| `PV.GoogleSearchConsoleModule.PageSpeed` | `js/pagespeed.js` | – |
| `PV.GoogleSearchConsoleModule.PageSpeedCharts` | `js/pagespeed-charts.js` (page speed, SEO score and history charts) | ChartJs |
| `PV.GoogleSearchConsoleModule.Styles` | `css/search-console.css` | – |

Templates include them through `<script asp-name="…" at="Foot">` and `<style asp-name="…">`. The names are constants in
`ResourceManagementOptionsConfiguration`. The module has no inline scripts or styles; configuration and texts for
JavaScript go through `data-*` attributes and are inserted via `textContent`. The exception is the content editor
panel, which inserts a ready HTML fragment from the server (section 7). Nothing is bundled or minified. When
moving to another Chart.js version, replace the local file, the CDN URL and the SRI hash.

## 9. Permissions and menu

| Permission | UI name | Protects |
| --- | --- | --- |
| `ManageGoogleSearchConsole` | Spravovat Google Search Console | settings editor (including the SEO audit), connection test, settings link in the widget, starting, stopping and re-evaluating the SEO audit, manual inspection and synchronization of indexing, sitemap check and submission, starting and stopping the page speed measurement, recalculating and changing the status of SEO tasks, sending the summary manually, updating the history |
| `ViewGoogleSearchConsole` | Zobrazit Google Search Console | dashboard, opportunities, comparison, cannibalization, detail, `GetDashboardData`, widget, content editor panel, SEO audit overview and results, indexing overview, detail and sitemaps, page speed overview, comparison and detail, SEO tasks and their export, history; implied by Manage |

Both are granted to the Administrator stereotype. `View` is implied by `Manage` (`ImpliedBy`): whoever may manage the
settings may also see the data. The Settings page is additionally guarded by Orchard Core's own settings-group
permission; `ManageGoogleSearchConsole` alone is not enough to open it.

Menu: **Tools → Analytics → Google Search Console → Dashboard / Opportunities / Comparison / Cannibalization / SEO audit / History / SEO audit / Indexing / Page speed / SEO tasks** (History and the last four only with the History, Audit, Indexing, PageSpeed or SeoTasks feature) and **Settings → Integrations → Google Search Console**
(icon from `NavigationItemText-googleSearchConsoleSettings.Id.cshtml`).

## 10. Known limitations and decisions

- The cache lives only in process memory (section 5).
- The encrypted key is bound to the tenant's Data Protection keys (section 3).
- The period ends 3 days before today, with fresh data one day before today (today would have only a fraction of the data).
- Search Console keeps data for 16 months, hence the upper limit of 480 days.
- Tables show only the first 10 rows (widget: 8); the API returns rows sorted by clicks.
- Analyses use only the 5,000 queries and pages with the most clicks. Low CTR is computed per page: the page position is
  an average over all its queries, so a page with many second-page queries may not be caught.
- The expected CTR curve is an indicative industry average; it does not account for brand queries or SERP features.
- The API may omit anonymized queries (privacy), so per-query totals and totals with the brand filter tend to be lower
  than the overall totals.
- The comparison pairs only the top 5,000 queries and pages of each period (see `IsTruncated`). A year-over-year
  comparison of longer periods runs into the 16-month history of Search Console.
- The comparison mode and fresh data are not carried over between Comparison and the other tabs.
- The content editor panel shows the data of the published address. After an address change (Autoroute), Google
  sees the new address only after it recrawls the page, and the panel does not find the old one. Items without
  Autoroute (`/Contents/ContentItems/…`) have no panel.
- Cannibalization is based only on the 50,000 query × page combinations with the most clicks and does not know the
  intent of the pages: two pages for different intents (e.g. a product and a how-to) may show up even though that is
  fine.
- SEO audit: the live state and the "only one audit at a time" lock live in process memory (`SeoAuditCoordinator`).
  On multiple servers each server may start its own audit, and only the server that started the audit sees its
  progress. After a restart a running audit does not finish; the background task marks it `Interrupted` within
  15 minutes.
- The SEO audit does not run JavaScript: it does not see content rendered only in the browser. It crawls only the
  same host (with or without `www`) and only `<a href>` links; it does not follow forms or links from JavaScript.
- The audit rules are heuristics: title and description lengths are counted in characters (Google truncates by
  pixel width), the structured data check knows only selected types and properties and does not validate values.
  Hreflang and link targets are judged only among crawled addresses (incomplete when the page limit is reached).
- Re-evaluation (`Analyze`) runs synchronously in the request; for large runs (thousands of pages) it takes seconds.
- The editor link finds only items with Autoroute and the home page, not items with a custom route of another
  module. It looks up current routes, so after an address change it no longer finds the old address from the run.
- The editor panel shows findings only from the latest evaluated run; an item the audit did not visit (limit,
  outside links and the sitemap) has no findings.
- Indexing: the lock and the quota counter live on one server; on multiple servers the inspections may overlap and the
  module's daily limit may be exceeded (Google then returns `QuotaExceeded`). Google's quota is shared by all tools
  calling the API for the same property; the module does not know about their usage.
- Indexing tracks only published items with Autoroute and the home page; addresses of other modules (lists, pages with
  a custom route) are not tracked. The address is built from the site base URL and the path without `IUrlHelper`, so
  custom route changes (e.g. a different prefix) are not known.
- Google's coverage state is translated only for known texts; Google may change the texts without notice.
- The sitemap check downloads the website's own sitemaps at the public address, so the server must be able to connect
  to itself (this fails behind some proxies or on a development computer). The comparison sees only sitemaps from
  robots.txt, Search Console and `sitemap.xml`, at most 50 files and 100,000 addresses; text sitemaps and RSS are not
  read.
- The sitemap submission requests the `webmasters` (write) scope; the service account needs the Full permission in
  Search Console.
- Page speed: the lock and the progress of the measurement live in the process memory (`PageSpeedCoordinator`); on
  several servers the runs may overlap. After a restart, a running measurement does not finish (finished measurements
  stay); the next one runs according to the schedule.
- The Lighthouse lab score varies between measurements by a few points; CrUX data is a 28-day rolling average and
  Google has it only for pages with enough Chrome traffic. Only pages available from the internet can be measured.
- The CrUX History API needs an API key and the Chrome UX Report API enabled in the key's project; without it only the
  trend charts are missing. The points are weekly 28-day rolling periods, so a change of the site shows only after
  several weeks.
- The page comparison groups opportunities by the Lighthouse audit `Id`; a shared opportunity does not have to have the
  same cause on all pages.
- Opportunity texts come from Google in the `locale` language; their details (list of files) are not stored, only the
  title, summary and saving.
- SEO tasks: the recalculation lock is in process memory (`SeoTaskCoordinator`); on several servers recalculations may
  overlap and the weekly e-mail may arrive more than once. Tasks reflect only the latest results of the sources;
  a resolution is verified only after a new audit, check or measurement. Traffic is matched by page address only
  (without canonicalization); addresses with a different form in GSC get zero. The score is the module's own indicative
  metric, not a Google value. A failed automatic e-mail is retried only after a week; meanwhile it can be sent manually.
- The metrics history has the daily site totals for the Web type and monthly snapshots of only the top 500 pages and
  queries (no countries, devices or brand filter), and starts at most 16 months before the feature was first enabled;
  Google does not provide older data. A snapshot is taken once after the month ends and is not updated later. The
  synchronization lock is in process memory.
- UI texts are English `msgid`s with a Czech translation, but feature names and descriptions, permission descriptions
  and log messages are in Czech.

## 11. Localization

Czech translation: `Localization/cs/PV.GoogleSearchConsoleModule.cs.po`. To use it, copy the file to the
`Localization/cs/` folder of the host application (again after every change). Texts in code and views are English
`msgid`s with a context (`msgctxt`) per type or view, for example:

- `PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleErrorLocalizer` – API error messages,
- `PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleSettingsValidator` – settings validation,
- `PV.GoogleSearchConsoleModule.Drivers.GoogleSearchConsoleSettingsDisplayDriver` – notifications after saving,
- `PV.GoogleSearchConsoleModule.Views.GoogleSearchConsoleSettings.Edit` – settings editor,
- `PV.GoogleSearchConsoleModule.Services.SearchConsoleDisplayNames` – device and search type names,
- `PV.GoogleSearchConsoleModule.Views.Admin._Toolbar` – filter,
- `PV.GoogleSearchConsoleModule.Views.Shared._SectionTabs` – shared row of tabs,
- `PV.GoogleSearchConsoleModule.Views.Admin.Opportunities` – Opportunities tab,
- `PV.GoogleSearchConsoleModule.Views.Admin.Comparison`, `…Views.Admin._ComparisonTable` – Comparison tab,
- `PV.GoogleSearchConsoleModule.Views.Admin._FilterNotice` – filter notices,
- `…Views.Admin.Detail`, `…Views.Admin.Cannibalization`, `…Views.Admin._OverviewChart` – detail, cannibalization, chart,
- `…Views.GoogleSearchConsoleContentPanel`, `…Views.ContentPanel.Index`, `…Controllers.ContentPanelController` – content editor panel,
- `…Audit.SeoAuditSettingsDisplayDriver`, `…Controllers.AuditController`, `…Views.SeoAuditSettings.Edit`,
  `…Views.Audit.Index`, `…Views.Audit.Run`, `…Views.Audit.Issue`, `…Views.Audit.Detail`, `…Audit.Services.SeoAuditRuleTexts`
  (rule names and recommendations), `…Audit.Services.SeoAuditCsvExporter` (CSV header) – SEO audit; the menu item is
  in the `…AdminMenu` context; findings in the editor panel are in `…Views.ContentPanel.Index`,
- `…Views.IndexingSettings.Edit`, `…Views.Indexing.Index`, `…Views.Indexing.Detail`, `…Views.Indexing.Sitemaps`,
  `…Views.Indexing._Tabs`, `…Views.Shared._IndexingStatus`, `…Controllers.IndexingController`,
  `…Indexing.Services.IndexingTexts` (statuses, coverage states and URL Inspection API enum values) – indexing; the
  menu item is in `…AdminMenu`, the heading "Indexing in Google" in `…Views.ContentPanel.Index` and `…Views.Audit.Detail`,
- `…PageSpeed.PageSpeedSettingsDisplayDriver`, `…Views.PageSpeedSettings.Edit`, `…Controllers.PageSpeedController`,
  `…Views.PageSpeed.Index`, `…Views.PageSpeed.Detail`, `…Views.PageSpeed.Compare`, `…Views.PageSpeed._Tabs`,
  `…PageSpeed.Services.PageSpeedTexts` (devices, assessments, PageSpeed Insights and CrUX errors),
  `…Views.Shared._PageSpeedStatus` – page speed; the menu item is in `…AdminMenu`, the heading "Page speed" in
  `…Views.ContentPanel.Index`, the widget kind in `…Widgets.GoogleSearchConsoleWidgetPartDisplayDriver`,
  `…Views.GoogleSearchConsoleWidgetPart.Edit` and `…Views.GoogleSearchConsoleWidget`,
- `…Controllers.SeoTasksController`, `…Views.SeoTasks.Index`, `…SeoTasks.Services.SeoTaskTexts` (names, recommendations,
  sources, severities and statuses of tasks), `…SeoTasks.SeoTaskSettingsDisplayDriver`, `…Views.SeoTaskSettings.Edit`,
  `…SeoTasks.Services.SeoTaskReportService` (e-mail texts), `…SeoTasks.Services.SeoTaskCsvExporter` (CSV header) – SEO
  tasks; the menu item is in `…AdminMenu`, the widget kind in `…Widgets.GoogleSearchConsoleWidgetPartDisplayDriver`,
  `…Views.GoogleSearchConsoleWidgetPart.Edit` and `…Views.GoogleSearchConsoleWidget`,
- `…Controllers.HistoryController`, `…Views.History.Index` – metrics history; the menu item is in `…AdminMenu`, the
  message about totals from the history in `…Views.Admin.Comparison`.

The same text used in two types or views needs two entries in the `.po` file (one per context).

## 12. Build and verification

```powershell
dotnet build PV.GoogleSearchConsoleModule.csproj
```

The module runs inside a host application (section 0). There are no test projects; changes are verified manually:

1. In **Features**, enable "Google Search Console Dashboard" (and optionally the widgets).
2. In **Settings → Integrations → Google Search Console**, enter the property and key, enable the module and save: a
   notification about a working connection must appear. Also check "Test connection" with unsaved values.
3. Invalid property, period or JSON: an error under the field, nothing is saved and the key is not returned to the form.
4. **Tools → Analytics → Google Search Console → Dashboard**: metrics, chart, tables, localized country and device names.
5. A foreign property: a message about missing access instead of zeros.
6. Filter above the dashboard: change the period and search type (images; Discover: no queries, position "—"); the
   tabs carry the selection. **Opportunities**: striking distance and low CTR tables, an info message for Discover.
   **Fresh data**: the chart ends yesterday, incomplete days are dashed. **Brand**: after filling in the expression in
   the settings, a query select and a notice above the data. **Comparison**: previous period and year over year, cards
   with changes, tables, a warning for a period older than 16 months. **Detail**: click through from a query or page in
   the tables, totals, chart, related table with links to the opposite detail; changing the filter stays on the detail.
   **Cannibalization**: queries with several pages, impression shares, an info message for Discover.
7. Enable the "Google Search Console – panel v editoru obsahu" feature and open a published page with Autoroute:
   for a type with SEO a card in the SEO tab, otherwise the panel at the bottom; data loads only once the panel is
   visible, metrics with the change against the previous period, queries, tips, links in a new window. Unpublished
   item: a message without an API call. Home page: address `/`.
8. Add a "Google Search Console" widget to the Admin Dashboard for each data kind and check there is no horizontal scrollbar.
9. Enable the "Google Search Console – SEO audit webu" feature. In the settings (SEO audit section) check the start
   address and limits, in **Tools → Analytics → Google Search Console → SEO audit** start an audit: the progress
   refreshes, after it finishes the run is in the list. In the results: status filters, address search, paging,
   redirects with a chain, pages blocked in robots.txt and pages only from the sitemap. Stopping a running audit:
   status Cancelled. Restarting the application during an audit: the run is marked Interrupted within 15 minutes.
10. After the audit, the results: score and counts, the **Findings** tab (rules by area), click-through to pages with
    a finding (detail, related address, title/description text), address **Detail**. For an older run the
    **Evaluate results** button. Test pages: missing title, duplicate description, H1, image without `alt`,
    invalid JSON-LD, link to a 404, canonical elsewhere, `noindex` in the sitemap.
11. A second audit: changes of the score and counts, the Change column, "Resolved since the previous run". Open the
    CSV export (all findings and a single rule) in Excel: columns, diacritics. The **Edit** button for a page with
    Autoroute and for the home page opens the editor. Content editor panel: SEO audit section with findings and
    the page score.
12. Enable the "Google Search Console – indexace" feature. In the settings, the Indexing section (limit, interval,
    automation). **Tools → Analytics → Google Search Console → Indexing**: **Synchronize pages** (notification with
    counts, the list of published pages with Autoroute and the home page), **Inspect now** (up to 20 pages, status and
    coverage state, last crawl, link to Search Console, quota counter). **Inspect** for a single page. Editing and
    publishing a page: after synchronization the "changed" badge. A foreign property or an invalid key: a red message
    at the top. With automation on, inspections within the limit are added after 10 minutes.
13. Indexing detail and reasons: the "Reasons by Google" card (counts, not indexed first), clicking a reason filters
    the list, "Clear the reason filter". Clicking a page name → detail (status, canonical, sitemaps, referring pages,
    rich results), **Inspect again** returns to the detail. A page with a canonical to another address: a warning in
    the detail and in the panel. Content editor panel of a tracked page: the "Indexing in Google" section, the detail
    in a new window. SEO audit address detail for a page with Autoroute: the "Indexing in Google" card. With the
    Indexing feature disabled: the panel and the audit without the section, no error.
14. The **Sitemaps** tab: **Check sitemaps** (notification), the Search Console list (dates, counts, errors), website
    sitemaps from robots.txt (OrchardCore.Sitemaps enabled) with address counts, comparison (a page excluded from the
    sitemap appears in "Missing from sitemaps"). Without allowing submission there are no Submit buttons. After
    checking **Allow submitting sitemaps** and with the Full permission: **Submit to Search Console** for a sitemap
    that is not submitted (then the "submitted" badge); with the Restricted permission the message "Google refused the
    sitemap".
15. Enable the "Google Search Console – rychlost stránek" feature. In the settings, the Page speed section: API key (not
    returned after saving, an empty field keeps it, "Remove the stored key" deletes it), pages (an invalid line → error
    with the line number, more than 20 → error), schedule. **Tools → Analytics → Google Search Console → Page speed**:
    **Measure now**, the progress refreshes, afterwards the table with scores and CWV. **Stop** during a measurement.
    Detail: Mobile / Desktop tabs, lab, CrUX of the page and the website (small site: "Google does not have enough
    data"), opportunities, history. Invalid key: red message at the top and the run ends after the first measurement.
    A page not on the internet (`localhost`): error with the page.
16. Page speed trend and comparison: with a key and the Chrome UX Report API enabled, after **Measure now** the detail
    has the "Real visitors over time" card with three charts (page and website, thresholds); a page without data shows
    only the website with a notice. Without the Chrome UX Report API a yellow message in the overview and detail. A
    second measurement right after does not reload the CrUX history (3 days). The "Lab scores over time" chart from two
    successful measurements. The **Page comparison** tab: Mobile / Desktop switch, bar chart, table (asterisk for lab
    values), common opportunities.
17. Speed in the panel and widget: the editor of a published page whose address is among the measured pages (try an
    address with `www` or a trailing slash in the settings) → "Page speed" section, detail in a new window; a page that
    is not measured has no section. Widget with the "Page speed" kind: table of pages with scores and the CWV dot, works
    even with Search Console not configured. PageSpeed feature disabled: the kind is missing in the widget editor, a
    stored widget shows a message.
18. Enable the "Google Search Console – SEO úkoly" feature. **Tools → Analytics → Google Search Console → SEO tasks**:
    **Recalculate now** (notification with counts), the score with its parts (a disabled feature: "not enabled"),
    tasks from the enabled sources sorted by impact, counts and filter, the **Detail** link to the source. **Resolved**
    on a task whose problem persists: reopened with the "reopened" label after the recalculation. Fixing a problem (e.g.
    a description added) + a new audit + recalculation: the task is "resolved automatically". **Ignore**: the task
    disappears from the open ones and the recalculation does not change it. Without Search Console a blue message about
    sorting by severity. The score trend chart from the second day.
19. SEO tasks, export and e-mail: **Export CSV** with a filter (Excel: columns, diacritics). Without the Email feature: a
    yellow message in the settings, the **Send summary e-mail** button is missing. With the Email feature enabled and set
    up: the SEO tasks section in the settings (an invalid address → field error, the e-mail on without recipients →
    error), **Send summary e-mail** (notification, an e-mail with the score, tasks, traffic and link; language by the
    default culture of the site). Wrong SMTP: a red notification with the error, and the error below the buttons and in
    the settings. Automatic sending: day of sending = today, after 7:00 within an hour at the latest.
20. Widget with the "SEO score and tasks" kind: score with its parts, numbers of errors, warnings and notices, 5 tasks
    (long names truncated, no horizontal scrollbar), the **SEO tasks** button; before the first recalculation the
    message "have not been calculated yet". SeoTasks feature disabled: the kind is missing in the widget editor, a stored
    widget shows a message.
21. Enable the "Google Search Console – historie metrik" feature. **Tools → Analytics → Google Search Console →
    History**: **Update now** (notification with the number of days, about 480 at the first update), stored range,
    table by year (asterisk for an incomplete year), monthly charts, table of months with the year-over-year change
    (first year "—"). A second update loads only the last ~10 days. Foreign property: red message "The last update
    failed". Property change in the settings: empty history, filled after an update; switching back shows the
    original history.
22. History, snapshots and comparison: after **Update now** the "Pages and queries by month" card with the Pages /
    Queries tabs, month selection, table with the change and the "new" / "dropped out" labels. A second update does not
    reload the snapshots. The **Comparison** tab: year over year with 365 days – a yellow warning until the history
    covers the whole last year's period; with covered history a blue message and last year's totals from the history.
    With the brand filter or the Images type the warning stays.
23. Shared tabs: on Overview, Opportunities, Comparison and Cannibalization and on the History, SEO audit (including
    results, rule and address detail), Indexing (Pages, Sitemaps, detail), Page speed (Overview, Comparison, detail)
    and SEO tasks pages the same row of tabs with the active section is below the heading. After disabling a feature
    its tab disappears. The period and type filter is carried between the first four tabs. Without a configured
    connection the tabs are shown above the "not configured" message.
