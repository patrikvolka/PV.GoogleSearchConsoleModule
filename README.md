# PV Google Search Console for Orchard Core

**English** · [Čeština](README.cs.md)

An [Orchard Core](https://orchardcore.net) 3.0.1 (.NET 10) module that shows Google Search Console data in the admin:
clicks, impressions, CTR and average position in Google Search, plus top queries, pages, countries and devices, for
web as well as image, video, news and Discover search, optionally only for brand or non-brand queries and including
fresh data. On top of the data it runs SEO analyses (striking-distance opportunities, low CTR for the position,
comparison with the previous period and year over year, cannibalization) and shows the detail of a single page or
query. It reads the data through the Search Analytics API (`Google.Apis.SearchConsole.v1`, REST) using a service account. It
offers an admin dashboard, optional Admin Dashboard widgets and settings on the standard Orchard Core Settings page.

The module only reads data. It never changes anything in Search Console and never submits pages to Google.

A non-technical guide for site administrators is in [GUIDE.md](GUIDE.md) (Czech: [NAVOD.md](NAVOD.md)).

License: [MIT](LICENSE).

---

## 0. Installation

Requirements: Orchard Core 3.0.1, .NET 10.

1. Clone the repository next to your Orchard Core host application.
2. Add a reference to the module in the host application project:

   ```xml
   <ProjectReference Include="..\PV.GoogleSearchConsoleModule\PV.GoogleSearchConsoleModule.csproj" />
   ```

3. Build and run the application.
4. In the admin, enable the feature "Google Search Console Dashboard" in **Configuration → Features**, and optionally
   "Google Search Console – widgety dashboardu" (dashboard widgets).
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
| License | MIT, no license key |
| NuGet | `Google.Apis.Auth` 1.77.0, `Google.Apis.SearchConsole.v1` 1.75.0.4234, `OrchardCore.AdminDashboard`, `OrchardCore.DisplayManagement`, `OrchardCore.Module.Targets`, `OrchardCore.Navigation.Core`, `OrchardCore.Settings` (all 3.0.1) |

The module version matches the Orchard Core version it targets (`<Version>` in the csproj, `Version` in
`Manifest.cs`, `ModuleVersion` of the resources).

**The main feature is declared explicitly in `Manifest.cs`.** Once a module has any `[assembly: Feature]`, Orchard
Core does not create a feature from `[assembly: Module]`. Types without a `[Feature]` attribute (Startup, controller,
menu, settings driver) belong to the feature whose Id equals the module Id. Without the explicit declaration the
services would not be registered and the widget driver would fail on a missing `IGoogleSearchConsoleService`.

The widgets are a separate feature so that the main module does not force OrchardCore.AdminDashboard to be enabled.

## 2. Project structure

| Path | Contents |
| --- | --- |
| `Manifest.cs` | module, main feature and widget feature |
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
| `Views/Admin/_OverviewChart.cshtml` | trend chart (dashboard and detail) |
| `Views/Admin/_Toolbar.cshtml` | tabs and filter (period, search type, brand, fresh data, comparison mode) |
| `Views/Admin/_FilterNotice.cshtml` | notices about the brand filter and fresh data |
| `Views/Admin/_ComparisonTable.cshtml` | comparison table (changes, new, lost) |
| `Views/GoogleSearchConsoleSettings.Edit.cshtml` | settings editor |
| `Views/GoogleSearchConsoleWidget.cshtml`, `GoogleSearchConsoleWidgetPart.Edit.cshtml` | widget and its editor |
| `Views/NavigationItemText-googleSearchConsoleSettings.Id.cshtml` | icon of the settings menu item |
| `wwwroot/js/` | `dashboard.js` (chart), `settings.js` (connection test), `region-names.js` (country names) |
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
account key is accepted. `ApplicationName` is `PV.GoogleSearchConsoleModule`.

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
with tabs and a GET form. The brand select is shown only with `BrandRegex` filled in (the partial loads the settings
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
- Kinds (`GoogleSearchConsoleWidgetKind`): `Overview`, `TopQueries`, `TopPages`, `TopCountries`, `Devices`. All take
  their data from `GetDashboardDataAsync(days)`; tables show the first 8 rows.
- Period: `null` (from the settings) or 7, 28, 90, 180, 365 days (`DayOptions`). Any other stored value is treated as `null`.
- The "Google Search Console overview" button opens the dashboard with the same period (`Index?days=`).
- The widget frame has no container padding: do not use `.row` (negative margins → horizontal scrollbar); tables use
  `table-layout: fixed` and narrow numeric columns (`.gsc-widget-table`).
- Roles without `ManageAdminDashboard` also need permission to view content of the "Google Search Console" type (the
  type is `Securable`).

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
| `PV.GoogleSearchConsoleModule.Styles` | `css/search-console.css` | – |

Templates include them through `<script asp-name="…" at="Foot">` and `<style asp-name="…">`. The names are constants in
`ResourceManagementOptionsConfiguration`. The module has no inline scripts or styles; configuration and texts for
JavaScript go through `data-*` attributes and are inserted via `textContent`. Nothing is bundled or minified. When
moving to another Chart.js version, replace the local file, the CDN URL and the SRI hash.

## 9. Permissions and menu

| Permission | UI name | Protects |
| --- | --- | --- |
| `ManageGoogleSearchConsole` | Spravovat Google Search Console | settings editor, connection test, settings link in the widget |
| `ViewGoogleSearchConsole` | Zobrazit Google Search Console | dashboard, opportunities, comparison, cannibalization, detail, `GetDashboardData`, widget; implied by Manage |

Both are granted to the Administrator stereotype. `View` is implied by `Manage` (`ImpliedBy`): whoever may manage the
settings may also see the data. The Settings page is additionally guarded by Orchard Core's own settings-group
permission; `ManageGoogleSearchConsole` alone is not enough to open it.

Menu: **Tools → Analytics → Google Search Console → Dashboard / Opportunities / Comparison / Cannibalization** and **Settings → Integrations → Google Search Console**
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
- Cannibalization is based only on the 50,000 query × page combinations with the most clicks and does not know the
  intent of the pages: two pages for different intents (e.g. a product and a how-to) may show up even though that is
  fine.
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
- `PV.GoogleSearchConsoleModule.Views.Admin._Toolbar` – tabs and filter,
- `PV.GoogleSearchConsoleModule.Views.Admin.Opportunities` – Opportunities tab,
- `PV.GoogleSearchConsoleModule.Views.Admin.Comparison`, `…Views.Admin._ComparisonTable` – Comparison tab,
- `PV.GoogleSearchConsoleModule.Views.Admin._FilterNotice` – filter notices,
- `…Views.Admin.Detail`, `…Views.Admin.Cannibalization`, `…Views.Admin._OverviewChart` – detail, cannibalization, chart.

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
7. Add a "Google Search Console" widget to the Admin Dashboard for each data kind and check there is no horizontal scrollbar.
