# PV Google Search Console pro Orchard Core

[English](README.md) · **Čeština**

Modul OrchardCore 3.0.2 (.NET 10), který v administraci zobrazuje data z Google Search Console: kliknutí, zobrazení,
CTR a průměrnou pozici ve vyhledávání Google, nejčastější dotazy, stránky, země a zařízení, pro web i obrázky, videa,
zprávy a Discover, volitelně jen pro značkové nebo neznačkové dotazy a včetně čerstvých dat. Nad daty počítá SEO
analýzy (příležitosti „na dosah“, nízké CTR vůči pozici, srovnání s předchozím obdobím a meziročně, kanibalizace)
a ukazuje detail jednotlivé stránky nebo dotazu, volitelně i v panelu editoru obsahu. Data čte přes Search
Analytics API (`Google.Apis.SearchConsole.v1`, REST) pod servisním účtem. Nabízí dashboard v administraci, volitelné
widgety pro Admin Dashboard a nastavení na standardní stránce Nastavení OrchardCore. Volitelná feature SEO audit
prochází web vlastním robotem, ukládá stav a SEO údaje stránek a vyhodnocuje je podle pravidel (nálezy a skóre).
Volitelná feature Indexace průběžně kontroluje publikované stránky přes URL Inspection API (stav v indexu Google).

Uživatelský návod pro administrátora je v [NAVOD.md](NAVOD.md) (anglicky [GUIDE.md](GUIDE.md)).

Licence: [MIT](LICENSE).

---

## 0. Instalace

Požadavky: Orchard Core 3.0.2, .NET 10.

1. Naklonujte repozitář vedle své hostitelské aplikace Orchard Core.
2. V projektu hostitelské aplikace přidejte odkaz na modul:

   ```xml
   <ProjectReference Include="..\PV.GoogleSearchConsoleModule\PV.GoogleSearchConsoleModule.csproj" />
   ```

3. Sestavte a spusťte aplikaci.
4. V administraci zapněte v **Konfigurace → Funkce** feature „Google Search Console Dashboard“, případně i
   „Google Search Console – widgety dashboardu“, „Google Search Console – panel v editoru obsahu“,
   „Google Search Console – SEO audit webu“, „Google Search Console – indexace“,
   „Google Search Console – rychlost stránek“, „Google Search Console – SEO úkoly“ a
   „Google Search Console – historie metrik“.
5. Volitelně: pro českou administraci zkopírujte `Localization/cs/PV.GoogleSearchConsoleModule.cs.po` do složky
   `Localization/cs/` hostitelské aplikace.
6. Nastavení v Googlu a v administraci popisuje [NAVOD.md](NAVOD.md).

## 1. Feature a závislosti

| | |
| --- | --- |
| Feature `PV.GoogleSearchConsoleModule` | „Google Search Console Dashboard“, kategorie SEO. Dashboard, nastavení, AJAX endpointy. |
| Závislosti | `OrchardCore.Admin`, `OrchardCore.Settings`, `OrchardCore.Resources` |
| Feature `PV.GoogleSearchConsoleModule.DashboardWidgets` | „Google Search Console – widgety dashboardu“. Widget pro Admin Dashboard. |
| Závislosti | `PV.GoogleSearchConsoleModule`, `OrchardCore.AdminDashboard`, `OrchardCore.Contents` |
| Feature `PV.GoogleSearchConsoleModule.ContentPanel` | „Google Search Console – panel v editoru obsahu“. Panel s daty stránky v editoru položek s Autoroute. |
| Závislosti | `PV.GoogleSearchConsoleModule`, `OrchardCore.Contents` |
| Feature `PV.GoogleSearchConsoleModule.Audit` | „Google Search Console – SEO audit webu“. Procházení webu robotem, zaznamenání stavu a SEO údajů stránek, vyhodnocení pravidel a skóre. |
| Závislosti | `PV.GoogleSearchConsoleModule` |
| Feature `PV.GoogleSearchConsoleModule.Indexing` | „Google Search Console – indexace“. Kontrola publikovaných stránek přes URL Inspection API, denní kvóta, fronta podle priority. |
| Závislosti | `PV.GoogleSearchConsoleModule`, `OrchardCore.Contents`, `OrchardCore.Autoroute` |
| Feature `PV.GoogleSearchConsoleModule.PageSpeed` | „Google Search Console – rychlost stránek“. Měření vybraných stránek přes PageSpeed Insights API v5 (Core Web Vitals z CrUX a Lighthouse), vývoj za 25 týdnů z CrUX History API, srovnání stránek, historie, plán na pozadí. |
| Závislosti | `PV.GoogleSearchConsoleModule` |
| Feature `PV.GoogleSearchConsoleModule.SeoTasks` | „Google Search Console – SEO úkoly“. Úkoly z problémů auditu, indexace a rychlosti seřazené podle dopadu (závažnost × návštěvnost z GSC), sledování vyřešení, souhrnné SEO skóre a jeho historie, týdenní e-mail se souhrnem, export do CSV. Zdroje a `IEmailService` (OrchardCore.Email) jsou volitelné služby. |
| Závislosti | `PV.GoogleSearchConsoleModule` |
| Feature `PV.GoogleSearchConsoleModule.History` | „Google Search Console – historie metrik“. Denní souhrnné metriky webu a měsíční snímky nejlepších stránek a dotazů (typ Web, finální data) uložené natrvalo, přehled po měsících a letech s meziroční změnou, srovnání dvou měsíců, souhrn srovnávaného období starší než 16 měsíců na záložce Srovnání. |
| Závislosti | `PV.GoogleSearchConsoleModule` |
| Licence | MIT, bez licenčního klíče |
| NuGet | `AngleSharp` 1.11.4 (HTML parser auditu), `Google.Apis.Auth` 1.77.0, `Google.Apis.SearchConsole.v1` 1.75.0.4234, `OrchardCore.AdminDashboard`, `OrchardCore.Autoroute.Core` (`AutoroutePartIndex` pro indexaci), `OrchardCore.DisplayManagement`, `OrchardCore.Email.Abstractions` (`IEmailService` pro týdenní souhrn), `OrchardCore.Module.Targets`, `OrchardCore.Navigation.Core`, `OrchardCore.Settings` (vše 3.0.2) |

Verze modulu odpovídá verzi OrchardCore, pro kterou je určený (`<Version>` v csproj, `Version` v `Manifest.cs`,
`ModuleVersion` u resources).

**Hlavní feature je v `Manifest.cs` deklarovaná výslovně.** Jakmile má modul nějaký `[assembly: Feature]`, OrchardCore
z `[assembly: Module]` samostatnou feature nevytvoří. Typy bez atributu `[Feature]` (Startup, controller, menu,
driver nastavení) patří do feature s Id modulu. Bez výslovné deklarace se služby neregistrují a driver widgetu
spadne na chybějící `IGoogleSearchConsoleService`.

Widgety a panel v editoru obsahu jsou samostatné feature, aby hlavní modul nevynucoval zapnutí OrchardCore.AdminDashboard
a OrchardCore.Contents a aby si každý zapnul jen to, co chce.

## 2. Struktura projektu

| Cesta | Obsah |
| --- | --- |
| `Manifest.cs` | modul, hlavní feature a feature widgetů, panelu v editoru, SEO auditu, indexace a rychlosti stránek |
| `Startup.cs` | registrace služeb hlavní feature, site display driveru, resources, menu a oprávnění |
| `Permissions.cs` | `ManageGoogleSearchConsole`, `ViewGoogleSearchConsole` (kap. 9) |
| `AdminMenu.cs` | položky Nástroje → Analytika a Nastavení → Integrace |
| `ResourceManagementOptionsConfiguration.cs` | Chart.js, skripty a styly modulu (kap. 8) |
| `Controllers/AdminController.cs` | dashboard (`Index`), příležitosti (`Opportunities`), srovnání (`Comparison`), kanibalizace (`Cannibalization`), detail (`Detail`), `GetDashboardData`, `TestConnection`, přesměrování `Settings` |
| `Drivers/GoogleSearchConsoleSettingsDisplayDriver.cs` | editor nastavení (`SiteDisplayDriver<GoogleSearchConsoleSettings>`) |
| `Models/GoogleSearchConsoleSettings.cs` | nastavení v site settings, konstanty období |
| `Models/GoogleSearchConsoleSettingsViewModel.cs` | formulář nastavení (sdílí ho editor i test připojení) |
| `Models/SearchConsoleData.cs` | modely řádků (`SearchConsoleMetrics` a odvozené), `SearchConsoleDashboardData`, `SearchConsoleTotals` |
| `Models/SearchConsoleQuery.cs` | obecný dotaz (`SearchConsoleQuery`, `SearchConsoleRow`), dimenze, typ vyhledávání, stav dat, filtry |
| `Models/SearchConsoleOpportunities.cs` | výsledky analýzy příležitostí |
| `Models/SearchConsoleComparisonData.cs` | výsledky srovnání období |
| `Models/SearchConsoleDetailData.cs` | detail stránky nebo dotazu (`SearchConsoleDetailKind`) |
| `Models/SearchConsoleCannibalizationData.cs` | výsledky kanibalizace |
| `Models/SearchConsoleChartViewModel.cs` | model grafu vývoje |
| `Models/SearchConsoleReportOptions.cs` | volby stránek (`SearchConsoleReportOptions`), filtr značky, režim srovnání, `SearchConsoleQueryResult` |
| `Models/SearchConsoleReportRequest.cs` | parametry stránek z URL (`days`, `type`, `brand`, `fresh`, `compare`, `page`, `query`) |
| `Models/SearchConsoleFilterNoticeViewModel.cs`, `SearchConsoleComparisonTableViewModel.cs` | modely partial šablon |
| `Models/SearchConsoleToolbarViewModel.cs` | záložky a filtr období a typu vyhledávání |
| `Services/IGoogleSearchConsoleService.cs`, `GoogleSearchConsoleService.cs` | dotazy na Search Analytics API (stránkování), cache, převod chyb |
| `Services/SearchConsoleAnalysisService.cs` | `ISearchConsoleAnalysisService`: analýzy nad `QueryRowsAsync` |
| `Services/SearchConsoleOpportunityAnalyzer.cs` | výpočty „na dosah“ a nízkého CTR (čisté funkce) |
| `Services/SearchConsoleCannibalizationAnalyzer.cs` | výpočet kanibalizace (čistá funkce) |
| `Services/SearchConsoleCtrCurve.cs` | orientační očekávané CTR podle pozice |
| `Services/SearchConsoleComparison.cs` | párování řádků dvou období (nové, ztracené, změny) |
| `Services/SearchConsoleReportFilters.cs` | filtry, období a stav dat z voleb, převody hodnot URL |
| `Services/SearchConsoleSearchTypes.cs` | převod typu vyhledávání na hodnotu API/URL, omezení Discover a Google Zpráv |
| `Services/IGoogleSearchConsoleSettingsService.cs`, `GoogleSearchConsoleSettingsService.cs` | čtení nastavení s dešifrovaným klíčem (cache na request) |
| `Services/GoogleSearchConsoleSettingsValidator.cs` | kontrola formuláře nastavení a normalizace property |
| `Services/GoogleSearchConsoleKeyProtector.cs` | šifrování klíče servisního účtu (Data Protection) |
| `Services/ServiceAccountKeyParser.cs` | kontrola JSON klíče (`type`, `client_email`, `private_key`) |
| `Services/GoogleSearchConsoleClientProvider.cs` | sdílený `SearchConsoleService` (singleton tenantu) |
| `Services/GoogleSearchConsoleCache.cs` | paměťová cache s klíči podle tenantu a property |
| `Services/SearchConsoleDateRange.cs` | výpočet období dotazu (zpoždění dat, pacifický čas) |
| `Services/GoogleSearchConsoleException.cs` | výjimka s druhem chyby (`GoogleSearchConsoleErrorKind`) |
| `Services/GoogleSearchConsoleErrorLocalizer.cs` | lokalizované hlášky chyb (controller, driver, widget) |
| `Services/SearchConsoleDisplayNames.cs` | čitelné názvy zařízení a zemí |
| `Widgets/` | feature widgetů: část, driver, migrace, startup, view modely |
| `Views/Admin/Index.cshtml` | dashboard |
| `Views/Admin/Opportunities.cshtml` | záložka Příležitosti |
| `Views/Admin/Comparison.cshtml` | záložka Srovnání |
| `Views/Admin/Cannibalization.cshtml` | záložka Kanibalizace |
| `Views/Admin/Detail.cshtml` | detail stránky nebo dotazu |
| `ContentPanel/` | feature panelu v editoru obsahu: startup a konstanty, `GoogleSearchConsoleContentDisplayDriver`, `ContentPageAddressResolver` |
| `Controllers/ContentPanelController.cs` | HTML fragment panelu (feature ContentPanel) |
| `Models/SearchConsolePageSummaryData.cs`, `SearchConsoleContentPanelData.cs` | souhrn stránky a stav panelu |
| `Services/SearchConsolePageAddress.cs` | veřejná adresa stránky a regulární výraz jejích variant (čistá funkce) |
| `Views/GoogleSearchConsoleContentPanel.cshtml` | zástupný panel v editoru |
| `Views/ContentPanel/Index.cshtml` | obsah panelu |
| `Audit/` | feature SEO auditu: `AuditStartup` (+ `AuditConstants`), `SeoAuditMigrations`, `SeoAuditBackgroundTask`, `SeoAuditSettingsDisplayDriver`, `SeoAuditAdminMenu` |
| `Audit/Models/` | `SeoAuditSettings` (+ view model), `SeoAuditRun`, `SeoAuditPage`, `SeoAuditIssue` (+ `SeoAuditSeverity`, `SeoAuditCategory`) |
| `Audit/Indexes/SeoAuditIndexes.cs` | `SeoAuditRunIndex`, `SeoAuditPageIndex`, `SeoAuditIssueIndex` a jejich providery |
| `Audit/Services/` | crawler (`SeoAuditCrawler`, `RobotsTxtRules`, `SitemapParser`, `SeoAuditHtmlParser`, `SeoAuditUrl`), běh (`SeoAuditCoordinator`, `SeoAuditLauncher`, `SeoAuditRunner`), vyhodnocení (`SeoAuditRules`, `SeoAuditAnalyzer`, `SeoAuditStructuredData`, `SeoAuditAnalysisService`, `SeoAuditRuleTexts`), dotazy (`SeoAuditQueryService`), export (`SeoAuditCsvExporter`), položka obsahu podle adresy (`SeoAuditContentLocator`) |
| `Controllers/AuditController.cs` | stránky SEO auditu, spuštění, zastavení, průběh, nálezy, detail adresy, nové vyhodnocení |
| `Views/SeoAuditSettings.Edit.cshtml` | sekce SEO auditu na stránce nastavení |
| `Views/Audit/Index.cshtml`, `Run.cshtml`, `Issue.cshtml`, `Detail.cshtml` | přehled běhů, výsledky běhu (nálezy a adresy), stránky s nálezem pravidla, detail adresy |
| `Indexing/` | feature indexace: `IndexingStartup` (+ `IndexingConstants`), `IndexingMigrations`, `IndexingBackgroundTask`, `IndexingSettingsDisplayDriver`, `IndexingAdminMenu` |
| `Indexing/Models/` | `IndexingSettings` (+ view model), `IndexingPage` (+ `IndexingInspection`, `IndexingRichResult`, `IndexingPriority`), `IndexingState`, `IndexingSitemapReport` (+ `IndexingGoogleSitemap`, `IndexingSiteSitemap`, `IndexingSitemapSource`, `IndexingSitemapPage`) |
| `Indexing/Indexes/IndexingPageIndex.cs` | `IndexingPageIndex` a provider |
| `Indexing/Services/` | klient API (`UrlInspectionClient`), kvóta (`IndexingQuota`), adresy (`IndexingAddressBuilder`), synchronizace (`IndexingPageSync`), kontroly (`IndexingInspector`, `IndexingCoordinator`), dotazy (`IndexingQueryService`), texty (`IndexingTexts`), sitemapy (`IndexingSitemapService`) |
| `Controllers/IndexingController.cs` | přehled indexace, ruční kontrola, synchronizace, kontrola jedné stránky |
| `Views/IndexingSettings.Edit.cshtml`, `Views/Indexing/Index.cshtml`, `Views/Indexing/Detail.cshtml` | sekce indexace na stránce nastavení, přehled indexace, detail sledované stránky |
| `Views/Shared/_IndexingStatus.cshtml` | stav indexace jedné stránky (panel v editoru, detail adresy auditu) |
| `Views/Shared/_PageSpeedStatus.cshtml` | rychlost jedné měřené stránky (panel v editoru) |
| `Views/Indexing/Sitemaps.cshtml`, `Views/Indexing/_Tabs.cshtml` | záložka Sitemapy, záložky indexace |
| `PageSpeed/` | feature rychlosti stránek: `PageSpeedStartup` (+ `PageSpeedConstants`), `PageSpeedMigrations`, `PageSpeedBackgroundTask`, `PageSpeedSettingsDisplayDriver`, `PageSpeedAdminMenu` |
| `PageSpeed/Models/` | `PageSpeedSettings` (+ view model), `PageSpeedMeasurement` (+ `PageSpeedStrategy`, `PageSpeedFieldData`, `PageSpeedFieldMetric`, `PageSpeedOpportunity`), `PageSpeedState`, `PageSpeedCruxHistoryStore` (+ `PageSpeedCruxHistory`) |
| `PageSpeed/Indexes/PageSpeedMeasurementIndex.cs` | `PageSpeedMeasurementIndex` a provider |
| `PageSpeed/Services/` | klienti API (`PageSpeedClient`, `PageSpeedException`, `PageSpeedCruxClient`), šifrování klíče (`PageSpeedApiKeyProtector`), seznam stránek (`PageSpeedPages`), běh (`PageSpeedCoordinator`, `PageSpeedLauncher`, `PageSpeedRunner`), dotazy (`PageSpeedQueryService`), prahy, formátování a texty (`PageSpeedTexts`) |
| `Controllers/PageSpeedController.cs` | přehled, srovnání a detail rychlosti, spuštění, zastavení, průběh |
| `Views/PageSpeedSettings.Edit.cshtml`, `Views/PageSpeed/Index.cshtml`, `Views/PageSpeed/Compare.cshtml`, `Views/PageSpeed/Detail.cshtml`, `Views/PageSpeed/_Tabs.cshtml` | sekce rychlosti na stránce nastavení, přehled, srovnání stránek, detail stránky, záložky Přehled / Srovnání stránek |
| `SeoTasks/` | feature SEO úkolů: `SeoTasksStartup` (+ `SeoTasksConstants`), `SeoTaskMigrations`, `SeoTaskBackgroundTask`, `SeoTaskSettingsDisplayDriver`, `SeoTasksAdminMenu` |
| `SeoTasks/Models/` | `SeoTask` (+ `SeoTaskSource`, `SeoTaskSeverity`, `SeoTaskStatus`), `SeoTaskState` (+ `SeoScorePoint`), `SeoTaskSettings` (+ view model) |
| `SeoTasks/Indexes/SeoTaskIndex.cs` | `SeoTaskIndex` a provider |
| `SeoTasks/Services/` | výpočty (`SeoTaskScoring`, `SeoTaskCodes`), sběr problémů a návštěvnosti (`SeoTaskCollector`, `SeoTaskProblem`, `SeoTaskCollection`), přepočet, dotazy a změna stavu (`SeoTaskService`, `SeoTaskCoordinator`), texty (`SeoTaskTexts`), týdenní e-mail (`SeoTaskReportService`), export (`SeoTaskCsvExporter`) |
| `Controllers/SeoTasksController.cs`, `Views/SeoTasks/Index.cshtml` | souhrnná stránka SEO úkolů, přepočet, změna stavu, export CSV, ruční odeslání souhrnu |
| `Views/SeoTaskSettings.Edit.cshtml` | sekce SEO úkolů (týdenní e-mail) na stránce nastavení |
| `History/` | feature historie metrik: `HistoryStartup` (+ `HistoryConstants`), `HistoryMigrations`, `HistoryBackgroundTask`, `HistoryAdminMenu` |
| `History/Models/` | `SearchConsoleDailyMetric`, `SearchConsoleHistoryState`, `SearchConsoleMonthlySnapshot` (+ `SearchConsoleSnapshotRow`) |
| `History/Indexes/SearchConsoleDailyMetricIndex.cs` | `SearchConsoleDailyMetricIndex`, `SearchConsoleMonthlySnapshotIndex` a jejich providery |
| `History/Services/SearchConsoleHistoryService.cs` | synchronizace, načtení a součty po měsících a letech (`SearchConsoleHistoryService`, `SearchConsoleHistoryCoordinator`, `SearchConsoleHistoryPeriod`) |
| `Controllers/HistoryController.cs`, `Views/History/Index.cshtml` | stránka historie, ruční aktualizace |
| `Views/Admin/_OverviewChart.cshtml` | graf vývoje (přehled a detail) |
| `Views/Admin/_Toolbar.cshtml` | společné záložky a filtr (období, typ vyhledávání, značka, čerstvá data, režim srovnání) |
| `Models/SearchConsoleSectionTabsViewModel.cs`, `Views/Shared/_SectionTabs.cshtml` | společný řádek záložek všech sekcí (enum `SearchConsoleSection`) |
| `Views/Admin/_FilterNotice.cshtml` | upozornění na filtr značky a čerstvá data |
| `Views/Admin/_ComparisonTable.cshtml` | tabulka srovnání (změny, nové, ztracené) |
| `Views/GoogleSearchConsoleSettings.Edit.cshtml` | editor nastavení |
| `Views/GoogleSearchConsoleWidget.cshtml`, `GoogleSearchConsoleWidgetPart.Edit.cshtml` | widget a jeho editor |
| `Views/NavigationItemText-googleSearchConsoleSettings.Id.cshtml` | ikona položky menu nastavení |
| `wwwroot/js/` | `dashboard.js` (graf), `settings.js` (test připojení), `region-names.js` (názvy zemí), `content-panel.js` (načtení panelu v editoru), `audit.js` (průběh auditu), `pagespeed.js` (průběh měření rychlosti), `pagespeed-charts.js` (grafy rychlosti) |
| `wwwroot/css/search-console.css` | styly dashboardu, editoru a widgetu |
| `wwwroot/lib/chart.js/chart.umd.min.js` | lokální kopie Chart.js 4.4.7 (licence MIT) |
| `Localization/cs/PV.GoogleSearchConsoleModule.cs.po` | zdroj překladů (kap. 11) |

## 3. Nastavení

### Úložiště (`GoogleSearchConsoleSettings`)

Uloženo v site settings pod klíčem `GoogleSearchConsoleSettings`. Čte se přes
`IGoogleSearchConsoleSettingsService.GetSettingsAsync()`: `site.GetOrCreate<GoogleSearchConsoleSettings>()`, kopie,
dešifrování klíče a cache v rámci requestu (služba je scoped). Každé volání vrací novou kopii, takže dešifrovaný klíč
se nedostane do sdílené instance webu v cache. Při chybě čtení služba vrátí výchozí nastavení a chybu zaloguje.

| Vlastnost | Výchozí | Význam |
| --- | --- | --- |
| `IsEnabled` | `false` | modul zapnutý |
| `SiteUrl` | `null` | property: `https://example.com/` (URL prefix, vždy s koncovým lomítkem) nebo `sc-domain:example.com` (doména) |
| `ServiceAccountKey` | `null` | JSON klíč servisního účtu, **v úložišti zašifrovaný** (prefix `protected:`) |
| `DataRetentionDays` | `30` | zobrazované období ve dnech, 7–480 (`MinDays`/`MaxDays`). Název zůstal kvůli kompatibilitě, modul žádná data neuchovává. |
| `BrandRegex` | `null` | regulární výraz značkových dotazů (RE2, nejvýše 4096 znaků); prázdný = filtr značky se nenabízí |

`IsConfiguredAsync()` vrací `true`, jen když je modul zapnutý a má property i klíč.

### Šifrování klíče

`GoogleSearchConsoleKeyProtector` (singleton) používá Data Protection tenantu (purpose
`PV.GoogleSearchConsoleModule.ServiceAccountKey`). Starší nešifrovaná hodnota (bez prefixu) se při čtení použije beze
změny a zašifruje se při dalším uložení. Když klíč nejde dešifrovat (jiné klíče Data Protection: přesun bez
`App_Data`, export nastavení na jinou instanci), zaloguje se chyba a modul se chová jako nenakonfigurovaný.
Purpose ani prefix neměnit, jinak uložené klíče nepůjdou přečíst.

Obsah klíče se **nikdy neloguje** a do formuláře se nikdy nevypisuje, ani po chybě validace.

### Editor nastavení

`GoogleSearchConsoleSettingsDisplayDriver`, skupina `googlesearchconsole` (`/Admin/Settings/googlesearchconsole`),
oprávnění `ManageGoogleSearchConsole`.

- Formulář, antiforgery token a tlačítko Uložit dává stránka Nastavení OrchardCore. Driver vrací editor jen
  s oprávněním, jinak `null`.
- Kontrolu formuláře dělá `GoogleSearchConsoleSettingsValidator.Validate(model, storedKey, requireConnection, modelState, prefix)`:
  - property: `sc-domain:` bez mezer, lomítek a dvojteček, nebo absolutní `http(s)` URL bez query a fragmentu;
    URL prefix dostane koncové „/“,
  - nově vložený klíč musí být JSON servisního účtu (`ServiceAccountKeyParser`),
  - období 7–480 dní (chybu převodu nečíselné hodnoty už zapsal model binder),
  - výraz značky: nejvýše 4096 znaků, musí jít zkompilovat v .NET a nesmí obsahovat konstrukce, které RE2 nezná
    (`(?=`, `(?!`, `(?<=`, `(?<!`, `\1`–`\9`, `\k<`). Plnou kompatibilitu s RE2 to nezaručuje, chybu syntaxe pak
    vrátí API při načtení dat,
  - u zapnutého modulu jsou property i klíč povinné.
- Klíč: prázdné pole = ponechat uložený, vložený JSON = nahradit, `RemoveServiceAccountKey` = odebrat.
- Při chybě validace driver nastavení nemění a OrchardCore web neuloží. Pole se vykreslí z ModelState.
  Textarea klíče nemá `TextAreaFor`/`asp-for` (vyplnila by odeslanou hodnotu z ModelState), název s prefixem skládá
  `Html.NameFor`.
- Zaškrtávací pole používají `Html.CheckBoxFor`, aby se doplnilo skryté `false`.
- Po platném uložení driver zavolá `IGoogleSearchConsoleCache.Invalidate()` a u zapnutého modulu
  `TestConnectionAsync(settings)` s **odeslanými** hodnotami (OrchardCore ukládá web až po driverech). Výsledek jde
  do notifikací vedle standardního „Nastavení webu bylo aktualizováno“.
- Stará adresa `/Admin/PV.GoogleSearchConsoleModule/Admin/Settings` jen přesměruje na skupinu nastavení.

## 4. Načítání dat (`IGoogleSearchConsoleService`)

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

- **Nenakonfigurovaný modul:** datové metody vrací prázdná data (bez výjimky). Volající má nejdřív zjistit
  `IsConfiguredAsync()`, aby uživateli ukázal hlášku.
- **Období** počítá `SearchConsoleDateRange.ForLastDays(days)`: počet dní se omezí na 7–480 a období končí
  `DataDelayDays` (3) dny před dneškem podle pacifického času (`America/Los_Angeles`, fallback UTC). Data za
  poslední dny jsou v Search Console neúplná a graf by na konci padal k nule. `days = null` znamená období z nastavení.
- **Dashboard** spouští 5 dotazů (dimenze `date`, `query`, `page`, `country`, `device`) souběžně přes `Task.WhenAll`.
  Nastavení se načte jednou předem, paralelní větve sahají jen na singletony (klient, cache), ne na scoped služby
  s YesSql session.
- Všechny dotazy jdou přes `QueryRowsCoreAsync(settings, SearchConsoleQuery)`; metody s jednou dimenzí řádky jen
  převedou na své modely. API vrací řádky seřazené podle kliknutí, řadí se jen vývoj v čase (podle data).
- **Typ vyhledávání** (`SearchConsoleSearchType` → parametr `type`: `web`, `image`, `video`, `news`, `discover`,
  `googleNews`). Discover a Google Zprávy nemají dimenzi `query` ani pozici (`SearchConsoleSearchTypes.SupportsQueries`):
  dashboard pro ně dotazy nenačítá a pozici zobrazí jako „—“, dotaz s dimenzí nebo filtrem `query` vyhodí
  `ArgumentException`. Widgety používají vždy web, finální data a bez filtru značky.
- **Volby stránek** (`SearchConsoleReportOptions`: `Days`, `SearchType`, `Brand`, `IncludeFreshData`) převádí na
  období, stav dat a filtry `SearchConsoleReportFilters` (`GetRange`, `GetDataState`, `Build`).
- **Filtr značky:** `Brand`/`NonBrand` přidá filtr `query` s `includingRegex`/`excludingRegex` a výrazem
  `BrandRegex`. Použije se jen s vyplněným výrazem a u typů s dotazy (`IsBrandFilterActive`), jinak se tiše
  ignoruje a modely vrací `Brand = All`. Filtruje všechny dotazy stránky (i vývoj v čase, stránky, země a zařízení).
  Google při filtrování podle dotazu vynechává anonymizované dotazy, součty jsou proto nižší.
- **Čerstvá data:** `IncludeFreshData` = `dataState = all` a období končí `FreshDataDelayDays` (1) den před
  dneškem místo 3 dnů. API pak v metadatech vrací `firstIncompleteDate`; dashboard ho předá grafu (`incompleteFrom`)
  a `dashboard.js` kreslí neúplné dny přerušovaně s poznámkou v tooltipu.
- **Souhrnné metriky** (`SearchConsoleTotals.From`) se počítají z denních řádků: CTR = kliknutí / zobrazení,
  pozice je průměr vážený zobrazeními. Není to průměr průměrů.
- Vrácené seznamy mohou pocházet z cache, **volající je nesmí měnit**.
- `TestConnectionAsync` používá vlastního dočasného klienta (`CreateClient`, uvolní se přes `using`), aby neuložený
  klíč nenahradil sdíleného klienta. Posílá dotaz za 7 dní s jedním řádkem, bez cache. Nezávisí na `IsEnabled`.

### Klient API

`GoogleSearchConsoleClientProvider` (singleton tenantu) drží jeden `SearchConsoleService` podle otisku SHA-256 klíče,
takže se znovu používá i OAuth token. Nový klient vznikne jen po změně klíče; vytváření chrání `SemaphoreSlim`,
klient a otisk jsou v jednom neměnném záznamu. Nahrazený klient se neuvolňuje (mohou ho používat běžící requesty),
aktuální se uvolní při ukončení tenantu. Údaje se načítají přes `CredentialFactory.FromJson<ServiceAccountCredential>`
se scope `webmasters.readonly`: přijme se jen klíč servisního účtu. `ApplicationName` je `PV.GoogleSearchConsoleModule`.
`GetWriteClientAsync` vrací odděleně cachovaného klienta se scope `webmasters` (zápis); používá ho jen odeslání
sitemapy (feature Indexing, s výslovným povolením v nastavení), ostatní volání zůstávají jen pro čtení.

### Obecný dotaz (`QueryRowsAsync`)

`SearchConsoleQuery` popisuje období, dimenze (`SearchConsoleDimensions`, pořadí = pořadí v `SearchConsoleRow.Keys`),
filtry (`SearchConsoleFilter`: `Equals`, `NotEquals`, `Contains`, `NotContains`, `IncludingRegex`, `ExcludingRegex`;
všechny v jedné skupině AND), typ vyhledávání, stav dat (`Final`/`All`) a `MaxRows`.

- API vrací nejvýše 25 000 řádků na volání (`ApiPageSize`). Při větším `MaxRows` služba načítá další stránky přes
  `startRow`, dokud API vrací plné stránky. `MaxRows` se omezí na 1–100 000 (`MaxRowsLimit`).
- Řádky bez očekávaného počtu klíčů se přeskočí.
- `QueryAsync` vrací `SearchConsoleQueryResult`: řádky, `FirstIncompleteDate` (metadata API, jen se `dataState = all`)
  a `IsTruncated` (API vrátilo tolik řádků, kolik dovoloval `MaxRows`). `QueryRowsAsync` vrací jen řádky.
- Výsledek se cachuje celý (kap. 5), vrácený seznam se nesmí měnit.
- Ve filtru `Operator` mapuje na vlastnost `ApiDimensionFilter.Operator__` (klientská knihovna přejmenovala klíčové slovo).

### Srovnání období

`SearchConsoleDateRange.PreviousPeriod()` (stejně dlouhé období těsně před) a `YearAgo()` (o rok dříve).
`SearchConsoleComparison.Compare(current, previous)` spáruje řádky podle hodnot dimenzí (rozlišuje velikost písmen)
a vrátí `SearchConsoleRowComparison` s `IsNew`, `IsLost`, `ClicksChange`, `ImpressionsChange` a `PositionChange`
(kladná = zlepšení). `TopDeclines`, `TopGains` (jen řádky v obou obdobích), `TopNew` a `TopLost` vyberou tabulky
záložky Srovnání. `SearchConsoleDateRange.StartsBeforeRetention` hlásí období starší než 16 měsíců.

## 4a. Analýzy (`ISearchConsoleAnalysisService`)

`GetOpportunitiesAsync(options)` načte souběžně 5 000 nejlepších dotazů a 5 000 stránek
(`QueryRowsAsync`) a spočítá:

| Analýza | Pravidlo (`SearchConsoleOpportunityAnalyzer`) | Řazení |
| --- | --- | --- |
| Dotazy na dosah | pozice ≥ 8 a < 21, zobrazení ≥ 20 | potenciál = zobrazení × očekávané CTR na 3. pozici − kliknutí |
| Nízké CTR vůči pozici | stránka, pozice ≤ 10,5, zobrazení ≥ 20, CTR < 50 % očekávaného | ztracená kliknutí = zobrazení × očekávané CTR − kliknutí |

Obě vrací nejvýše 50 řádků. Prahy jsou konstanty analyzátoru. Očekávané CTR (`SearchConsoleCtrCurve`) je tabulka pro
pozice 1–20 z veřejných studií CTR s lineární interpolací, za 20. pozicí 0,3 %. Je jen orientační.

Služba nejdřív načte nastavení (settings service si ho pamatuje na request), teprve pak spouští paralelní dotazy, aby
souběžné větve nesahaly na YesSql session. U typů bez dotazů vrací `IsSupported = false` bez volání API.

`GetComparisonAsync(options, mode)` srovná aktuální období s předchozím (`PreviousPeriod`) nebo o rok dříve
(`YearOverYear`), vždy s finálními daty (čerstvá data by aktuální období znevýhodnila). Souběžně načte pro obě období
denní řádky (souhrn přes `SearchConsoleTotals.From`), 5 000 stránek a u typů s dotazy 5 000 dotazů. Vrací souhrny,
po 20 řádcích poklesů a růstů dotazů i stránek, nové a ztracené dotazy, `ComparisonStartsBeforeRetention`
a `IsTruncated` (některý seznam byl oříznutý, „nové“ a „ztracené“ pak nemusí být skutečně nové).

`GetDetailAsync(options, kind, key)` přidá k filtrům voleb filtr `page` nebo `query` s operátorem `equals` a souběžně
načte denní řádky (souhrn, graf, `FirstIncompleteDate`) a 250 souvisejících řádků: u stránky dimenzi `query`, u dotazu
dimenzi `page`. Detail dotazu u typů bez dotazů vrací `IsSupported = false` bez volání API, detail stránky pak jen
souhrn a vývoj.

`GetCannibalizationAsync(options)` načte až 50 000 kombinací `query` × `page` (dvě stránky API) a
`SearchConsoleCannibalizationAnalyzer.Find` je vyhodnotí:

- řádky stránky s fragmentem (`…#sekce`, rozbalené odkazy ve výsledcích) se sloučí se stránkou bez fragmentu
  (pozice vážená zobrazeními), jinak by se jedna stránka tvářila jako několik soupeřících,
- dotaz musí mít aspoň 20 zobrazení a aspoň dvě stránky s podílem zobrazení ≥ 10 % (`DefaultMinShare`),
- řadí se podle `SplitImpressions` (zobrazení mimo nejsilnější stránku), vrací 50 dotazů; stránky pod prahem
  se jen spočítají (`OtherPages`).

`GetPageSummaryAsync(options, pageRegex)` přidá filtr `page` s `includingRegex` a souběžně načte denní řádky
aktuálního a předchozího období (`PreviousPeriod`, souhrny přes `SearchConsoleTotals.From`), až 20 variant adresy
(řazené podle zobrazení, první je `MainPage`) a u typů s dotazy 10 nejčastějších dotazů. Navíc nastaví
`IsStrikingDistance` a `IsLowCtr` podle stejných prahů jako `SearchConsoleOpportunityAnalyzer`, ale pro celou
stránku (všechny varianty dohromady).

## 5. Cache

`GoogleSearchConsoleCache` (singleton tenantu nad `IMemoryCache`):

- klíč `PV.GoogleSearchConsoleModule:{tenant}:{siteUrl}:{od}:{do}:{typ}:{stav dat}:{maxRows}:{dimenze}[:{filtry}]`
  (`SearchConsoleQuery.GetCacheKey`; výraz filtru je uvozený délkou, takže se klíče nemohou překrývat). Obsahuje
  konkrétní data, takže se po posunu období (o půlnoci pacifického času) data načtou znovu,
- platnost 1 hodina (`GoogleSearchConsoleCache.Expiration`); data Search Console se mění zhruba jednou denně,
- všechny záznamy jsou navázané na jeden `CancellationTokenSource`; `Invalidate()` ho zruší a nahradí. Volá ho driver
  nastavení po každém platném uložení,
- dashboard i widgety sdílí stejné záznamy (widget volá `GetDashboardDataAsync`),
- chyby se necachují.

Cache je jen v paměti procesu. Na více serverech má každý server vlastní cache a mazání po uložení se týká jen
serveru, který nastavení uložil.

## 6. Chyby

Servis chyby nelogují ani nepolykají. `ExecuteQueryAsync` je převede přes `GoogleSearchConsoleException.From`
a zalogovat a zobrazit je má volající (controller, driver, widget):

| `GoogleSearchConsoleErrorKind` | Zdroj |
| --- | --- |
| `NotConfigured` | test připojení bez property nebo klíče |
| `InvalidCredentials` | klíč nejde načíst, `TokenResponseException`, HTTP 401 |
| `ApiNotEnabled` | důvod `accessNotConfigured` (API není v projektu Google Cloud povolené) |
| `PermissionDenied` | HTTP 403, 404 (servisní účet nemá přístup k property, nebo property neexistuje) |
| `QuotaExceeded` | důvody `rateLimitExceeded`, `userRateLimitExceeded`, `quotaExceeded`, `dailyLimitExceeded`, HTTP 429 |
| `Unavailable` | HTTP 500, 502, 503, 504, chyby sítě a timeouty |
| `Unknown` | ostatní |

`IGoogleSearchConsoleErrorLocalizer.GetMessage` z druhu udělá českou hlášku (prostý text pro JSON, widget i notifikace;
`IHtmlLocalizer` argumenty HTML-kóduje). Controller loguje očekávané chyby jako Warning, neočekávané jako Error.

## 7. Administrace

### Dashboard (`AdminController`)

| Akce | Popis |
| --- | --- |
| `Index(request)` | dashboard; `days` mimo 7–480 se ignoruje a použije se období z nastavení, neznámý `type` = web, `brand` = `all`/`brand`/`nonbrand`, `fresh` = čerstvá data. Nenakonfigurovaný modul → hláška s odkazem do nastavení. |
| `Opportunities(request)` | záložka Příležitosti (kap. 4a), parametry jako `Index` |
| `Comparison(request)` | záložka Srovnání (kap. 4a), navíc `compare` = `previous`/`yoy`; `fresh` se ignoruje |
| `Cannibalization(request)` | záložka Kanibalizace (kap. 4a), parametry jako `Index` |
| `Detail(request)` | detail stránky (`page`) nebo dotazu (`query`; stránka má přednost), nejvýše 2 048 znaků; bez hodnoty přesměruje na `Index` |
| `GetDashboardData(request)` | JSON dat přehledu; neplatné `days` → 400, chyba API → `{ error }` |
| `TestConnection(model)` | POST s antiforgery; testuje **odeslané** (neuložené) hodnoty, prázdné pole klíče = uložený klíč. Vrací `{ success, message }`. |
| `Settings()` | přesměrování na `/Admin/Settings/googlesearchconsole` |

Parametry z URL binduje `SearchConsoleReportRequest` (`[FromQuery]`) a `ToOptions()` je převede na platné volby.

Stránky sdílí `RenderAsync` (oprávnění, konfigurace, převod chyb na `ViewBag.Error`) a partial `_Toolbar` se
společnými záložkami a GET formulářem.

**Společný řádek záložek** (`Views/Shared/_SectionTabs.cshtml`, model `SearchConsoleSectionTabsViewModel` s aktivní
`SearchConsoleSection` a volitelnými route hodnotami filtru) je na všech stránkách modulu v administraci, hned pod `<h1>`:
Přehled, Příležitosti, Srovnání, Kanibalizace a pak Historie, SEO audit, Indexace, Rychlost stránek a SEO úkoly (pořadí
jako v menu). Další sekce se ukáží jen se zapnutou feature (`IShellFeaturesManager.GetEnabledFeaturesAsync`, Id
z `…Constants.FeatureId`). Oprávnění se nekontroluje, protože všechny sekce vyžadují stejné `ViewGoogleSearchConsole`.
Filtr se přenáší jen do prvních čtyř záložek (z `_Toolbar`). Na stránkách s nenakonfigurovaným připojením se řádek
vykreslí sám, bez filtru. Detaily (stránky a dotazu, adresy v auditu, indexace, rychlosti) mají aktivní svou sekci,
detail stránky a dotazu žádnou. Druhou úroveň záložek (`Indexing/_Tabs`, `PageSpeed/_Tabs`, karty výsledků auditu)
mají stránky pod popisem. Výběr značky se zobrazí jen s vyplněným `BrandRegex` (partial si nastavení načte sám),
čerstvá data mimo Srovnání, režim srovnání jen na Srovnání. Odkazy záložek přenáší období, typ vyhledávání a značku;
čerstvá data a režim srovnání jen tehdy, když je aktuální stránka zná (Srovnání nezná čerstvá data, ostatní stránky
režim srovnání). Upozornění na filtr značky a čerstvá data vykresluje `_FilterNotice`.

Dotazy a stránky v tabulkách přehledu, příležitostí, srovnání, kanibalizace i detailu odkazují na detail
(`SearchConsoleToolbarViewModel.GetDetailRouteValues` zachová období, typ, značku a čerstvá data). Detail nemá
aktivní záložku, filtr nese stránku nebo dotaz ve skrytém poli. Graf (`_OverviewChart`) sdílí přehled a detail;
na stránce smí být jen jeden (pevné id canvasu). Výběr
období nabízí 7, 28, 90, 180, 365 a 480 dní a navíc aktuální období, pokud mezi nimi není (např. z nastavení).

Dashboard je akce `Index` controlleru `Admin` v area `PV.GoogleSearchConsoleModule`. Odkazy se vždy skládají přes `Url.Action` s `area`
(funguje s prefixem tenantu i se změněným `AdminUrlPrefix`).

Data grafu jsou v šabloně jako `<script type="application/json" data-gsc-chart-data>` (`JsonSerializer` kóduje `<`,
`>` a `&`). Popisky dat formátuje server podle kultury uživatele, `dashboard.js` je jen vykreslí.

### Test připojení na stránce nastavení

`settings.js` posílá `FormData` formuláře stránky nastavení. Pole editoru mají prefix driveru
(`GoogleSearchConsoleSettings.SiteUrl`), tlačítko ho nese v `data-prefix` a skript ho před odesláním odstraní; pole
ostatních částí stránky se neposílají. Controller pak binduje `GoogleSearchConsoleSettingsViewModel` bez prefixu.
Výsledek se zobrazí jako toast se stejným markupem, jaký TheAdmin používá pro `INotifier`.

### Widget Admin Dashboardu

- Typ obsahu `GoogleSearchConsoleWidget` (stereotyp `DashboardWidget`, `Securable`) s částí
  `GoogleSearchConsoleWidgetPart` (`Kind`, `Days`). Zakládá ho `GoogleSearchConsoleWidgetMigrations`, `DashboardPart`
  (pozice, velikost) připojí AdminDashboard sám.
- `GoogleSearchConsoleWidgetPartDisplayDriver` vykresluje jen v zobrazení `DetailAdmin` a jen s
  `ViewGoogleSearchConsole`. Bez konfigurace nebo při chybě API zobrazí hlášku místo dat. Odkaz do
  nastavení dostane jen uživatel s `ManageGoogleSearchConsole`.
- Druhy (`GoogleSearchConsoleWidgetKind`): `Overview`, `TopQueries`, `TopPages`, `TopCountries`, `Devices` berou data
  z `GetDashboardDataAsync(days)`, tabulky ukazují prvních 8 řádků. `PageSpeed` (5) bere měřené stránky
  z `PageSpeedQueryService.GetOverviewAsync` (služba volitelně z `RequestServices`; bez feature PageSpeed hláška),
  nepotřebuje konfiguraci Search Console ani období; editor ho nabízí jen se zapnutou feature (`PageSpeedAvailable`)
  nebo když je už uložený. Tlačítko pod ním vede na přehled rychlosti. `SeoTasks` (6) bere stav, počty a 5 otevřených
  úkolů s největším dopadem ze `SeoTaskService` (volitelně z `RequestServices`, bez feature SeoTasks hláška); názvy
  připravuje driver přes `SeoTaskTexts` do `SeoTaskWidgetRow`, protože šablona nesmí `SeoTaskTexts` injektovat (bez
  feature by se nevykreslila). Editor ho nabízí jen se zapnutou feature (`SeoTasksAvailable`), tlačítko vede na SEO
  úkoly. Tabulka úkolů má vlastní třídu `.gsc-widget-tasks`.
- Období: `null` (podle nastavení) nebo 7, 28, 90, 180, 365 dní (`DayOptions`). Jiná uložená hodnota se bere jako `null`.
- Tlačítko „Přehled Google Search Console“ otevře dashboard se stejným obdobím (`Index?days=`).
- Rámeček widgetu nemá padding kontejneru: nepoužívat `.row` (záporné okraje → vodorovný posuvník), tabulky mají
  `table-layout: fixed` a úzké číselné sloupce (`.gsc-widget-table`).
- Role bez `ManageAdminDashboard` potřebují i oprávnění zobrazit obsah typu „Google Search Console“ (typ je `Securable`).

### Panel v editoru obsahu (feature `ContentPanel`)

- `GoogleSearchConsoleContentDisplayDriver` (`ContentDisplayDriver`, registrovaný jako `IContentDisplayDriver`)
  přidá do editoru zástupný tvar `GoogleSearchConsoleContentPanel`. Jen pro hlavní položku (prázdný
  `HtmlFieldPrefix`), s Id (ne při vytváření), s `ViewGoogleSearchConsole`, pro typy s `AutoroutePart` a jen
  u nakonfigurovaného modulu.
- Umístění: typ se `SeoMetaPart` → karta „Google Search Console“ v záložce SEO (`Parts#SEO;50%Google Search Console;90`),
  jinak `Parts:after` s vlastním rámečkem (`InCard`).
- `content-panel.js` načte obsah až ve chvíli, kdy je panel vidět (`IntersectionObserver`, např. po přepnutí na
  záložku SEO), z `ContentPanelController.Index(contentItemId)` (admin route
  `/Admin/PV.GoogleSearchConsoleModule/ContentPanel/Index`). Odpověď je HTML fragment, který skript vloží přes
  `innerHTML`; texty v něm zakódoval Razor. Otevření editoru tak nečeká na Google ani nečerpá kvótu.
- Controller ověří `ViewGoogleSearchConsole` a konfiguraci, načte **publikovanou** verzi (Google zná jen tu; bez ní
  stav `NotPublished` bez volání API) a převede ji na adresu (`ContentPageAddressResolver`):
  - cesta z `ContentItemMetadata.DisplayRouteValues` přes `Url.RouteUrl` (Autoroute ji převede na svou cestu
    včetně prefixu tenantu); položka, jejíž cesta zobrazení je `ISite.HomeRoute`, má cestu `{PathBase}/`,
  - host: u property typu URL prefix z property, u domény ze základní URL webu (`ISite.BaseUrl`), jinak z požadavku;
    když host do domény nepatří (např. `localhost`), hledají se stránky domény i všech subdomén,
  - `SearchConsolePageAddress.BuildPageRegex` sestaví výraz RE2 pro všechny varianty adresy: `http`/`https`,
    s `www` i bez, s lomítkem na konci i bez, s dotazem nebo fragmentem. Metaznaky escapuje vlastní funkce, protože
    `Regex.Escape` escapuje i mezery, což RE2 nepřijme.
- Data: `GetPageSummaryAsync` s výchozími volbami (období z nastavení, web, finální data, bez filtru značky).
- Se zapnutou feature SEO audit panel doplní nálezy adresy z posledního vyhodnoceného běhu
  (`SearchConsoleContentPanelAudit`): služby auditu bere volitelně z `RequestServices` (bez feature nejsou
  zaregistrované), stránku hledá jako cestu adresy na hostu výchozí adresy auditu, pak jako adresu samotnou. Chyba
  při čtení nálezů se jen zaloguje, data Search Console se zobrazí dál.
- Se zapnutou feature Indexace panel ukáže stav indexace položky (`SearchConsoleContentPanelData.Indexing`,
  `IndexingQueryService` volitelně z `RequestServices`, hledá se podle `ContentItemId`) sdíleným partialem
  `_IndexingStatus` s `ViewData["NewWindow"] = true`. Chyba se jen zaloguje.
- Se zapnutou feature PageSpeed panel ukáže rychlost, když je adresa položky mezi měřenými stránkami
  (`SearchConsoleContentPanelData.PageSpeed`, `PageSpeedQueryService.FindByUrlAsync`: porovnání podle `MatchKey`, tj.
  host bez `www.`, cesta bez procentového kódování a koncového lomítka a dotaz, bez ohledu na schéma a velikost
  písmen), sdíleným partialem `_PageSpeedStatus` s `ViewData["NewWindow"] = true`. Chyba se jen zaloguje.
- Odkazy z panelu (detail stránky, detail dotazu, přehled) se otevírají v novém okně, aby se neztratily neuložené
  změny v editoru.

### SEO audit (feature `Audit`)

Vlastní crawler, který projde web jako robot vyhledávače, uloží stav a SEO údaje každé stránky a vyhodnotí nad nimi
pravidla (nálezy se závažností a skóre). Na Search Console API nezávisí (funguje i bez nakonfigurovaného modulu).

**Nastavení** (`SeoAuditSettings` v site settings, editor `SeoAuditSettingsDisplayDriver` na stejné skupině
`googlesearchconsole` jako připojení, tvar `SeoAuditSettings_Edit` v `Content:10`, oprávnění Manage):

| Vlastnost | Výchozí | Rozsah / význam |
| --- | --- | --- |
| `StartUrl` | `null` | absolutní `http(s)` URL; prázdné = `ISite.BaseUrl` (`SeoAuditRunner.ResolveStartUri`) |
| `UseSitemap`, `SitemapUrl` | `true`, `null` | sitemapa z nastavení, jinak z robots.txt, jinak `/sitemap.xml` |
| `FollowLinks` | `true` | procházet odkazy z HTML |
| `MaxPages` | 500 | 10–5 000 |
| `MaxDepth` | 10 | 0–50 (hloubka prokliku od výchozí stránky) |
| `DelayMs` | 500 | 100–10 000; použije se max(DelayMs, Crawl-delay z robots.txt omezený na 10 s) |
| `ScheduleDays` | 0 | 0 = jen ručně, jinak 1–30 dní |
| `KeepRuns` | 5 | 1–20 uchovávaných běhů |

**Data** (YesSql dokumenty, migrace `SeoAuditMigrations`):

- `SeoAuditRun` – jeden běh: `RunId`, `Status` (`Running`, `Completed`, `Cancelled`, `Failed`, `Interrupted`),
  `Trigger` (`Manual`, `Scheduled`), kdo a kdy, výchozí URL, stav robots.txt, počet adres ze sitemapy, souhrnné počty,
  `LimitReached`, `Error` a souhrn vyhodnocení (`AnalyzedUtc`, `Score`, `Errors`, `Warnings`, `Notices`,
  `RuleCounts` = počet stránek podle pravidla). Index `SeoAuditRunIndex` (`RunId`, `Status`, `StartedUtc`).
  Vlastnost `Id` (Id dokumentu) je nutná: YesSql po `SaveChangesAsync` objekty nesleduje a běh bez Id by se při
  dalším `SaveAsync` vložil jako nový dokument. Kopie z verze bez Id maže `MarkInterruptedRunsAsync` (ponechá nejnovější).
- `SeoAuditPage` – jedna adresa běhu: zdroj (`Start`, `Link`, `Sitemap`, `Redirect`), hloubka (-1 = jen ze sitemapy),
  `FoundOn`, `InSitemap`, `BlockedByRobots`, stav, řetězec přesměrování (`SeoAuditRedirect`), finální URL a stav,
  typ obsahu, čas odezvy, velikost, a u HTML: titulek, meta description, meta robots, `X-Robots-Tag`, canonical,
  jazyk, H1, úrovně nadpisů, obrázky (bez `alt`), počet slov, hreflang, JSON-LD bloky, interní a externí odkazy,
  nezabezpečené zdroje na HTTPS stránce. Index `SeoAuditPageIndex` (`RunId`, `Url` ≤ 2 048, `StatusCode`, `Depth`,
  `BlockedByRobots`, `IsHtml`) s indexem `IDX_SeoAuditPage_RunId`. Vyhodnocení doplní `Inlinks` (počet prošlých
  stránek, které na adresu odkazují), `Issues` (`SeoAuditIssue`: `RuleId`, nelokalizovaná `Detail`, `Related` adresa;
  nejvýše jeden nález na pravidlo) a `Score`. `Id` je Id dokumentu (vyplňuje YesSql).
- `SeoAuditIssueIndex` (`RunId`, `RuleId`, index `IDX_SeoAuditIssue_RunId`) mapuje každý nález stránky na řádek
  (MapIndex s více řádky na dokument); slouží k výpisu stránek s nálezem pravidla. Přidává ho migrace 2
  (`UpdateFrom1Async`).
- Staré běhy (nad `KeepRuns`) maže `SeoAuditRunner.DeleteOldRunsAsync` i se stránkami (po dávkách 500).

**Crawler** (`Audit/Services/`):

- `SeoAuditCrawler` – BFS od výchozí adresy, pak fáze sitemapy (adresy, které procházení nenašlo). Jen stejný web
  (`SeoAuditUrl.IsSameSite`: stejný host bez ohledu na `www` a schéma, stejný port), bez fragmentů, bez souborů podle
  přípony (`IsAsset`). User-Agent `PVSeoAudit/3.0.2 (Orchard Core SEO audit)`, skupina v robots.txt `PVSeoAudit`.
- Přesměrování ručně (`AllowAutoRedirect = false`, nejvýše 10), cíl na stejném webu se zařadí do fronty se zdrojem
  `Redirect`. HTML se čte nejvýše 5 MB, kódování z hlavičky. Chyby se ukládají jako texty `Timeout`,
  `Too many redirects`, `Invalid redirect location` (view je překládá).
- `RobotsTxtRules` – RFC 9309: skupina podle User-Agent (jinak `*`), nejdelší shoda vyhrává, při shodě vyhrává
  `Allow`, zástupné znaky `*` a `$`, `Crawl-delay`, `Sitemap`. Neúspěšná odpověď nebo chyba sítě = vše povoleno
  (RFC 9309 při 5xx doporučuje zákaz; audit je diagnostika, proto prochází dál a stav ukáže ve výsledcích).
- `SitemapParser` – `urlset` i `sitemapindex` (nejvýše 20 souborů, `MaxPages × 2` adres), `DtdProcessing.Prohibit`.
- `SeoAuditHtmlParser` – AngleSharp 1.11.4 (stejná verze jako HtmlSanitizer v OrchardCore); limity: 500 interních
  a 200 externích odkazů, 10 bloků JSON-LD po 50 000 znacích, 200 nadpisů, texty 1 000 znaků.
- HttpClient `PV.GoogleSearchConsoleModule.Audit` (timeout 30 s, dekomprese, `PooledConnectionLifetime` 5 min).

**Vyhodnocení pravidel** (`SeoAuditAnalysisService` + čistý `SeoAuditAnalyzer`):

- Spouští ho `SeoAuditRunner` po dokončeném i zastaveném běhu a akce `Analyze` (nové vyhodnocení uložených stránek,
  např. starších běhů nebo po aktualizaci pravidel). Selhání vyhodnocení běh nezmění, jen se zaloguje.
- Dva průchody po 200 stránkách, aby se celé stránky nedržely v paměti: `Collect` zaznamená údaje napříč stránkami
  (stav adres, počty odkazů, titulky a popisy indexovatelných stránek, hreflang) a Id dokumentů; `Analyze` pak
  načítá stránky podle Id, zapíše nálezy a skóre a stránky uloží.
- Katalog pravidel je `SeoAuditRules` (Id, oblast `SeoAuditCategory`, závažnost `SeoAuditSeverity`, prahy). Id se
  ukládají do výsledků, neměnit je; závažnost a oblast lze měnit bez úpravy dat. Názvy, doporučení a čitelné
  podrobnosti dává `SeoAuditRuleTexts` (lokalizace).
- Oblasti a pravidla: **technické** (4xx, 5xx, nenačteno, nefunkční / řetězové / dočasné přesměrování, odkazy na
  nefunkční a přesměrované adresy, canonical nefunkční nebo jinam, noindex, sitemapa vs. noindex / canonical / stav /
  robots.txt, smíšený obsah, odezva nad 2 s, hreflang bez odkazu na sebe, bez zpětného odkazu a na nefunkční adresu),
  **titulek a popis** (chybí, délka 30–60 a 70–160 znaků, duplicity), **struktura** (H1 chybí / více, přeskočená úroveň
  nadpisu, obrázky bez `alt`, méně než 200 slov, chybí `lang`), **strukturovaná data** (neplatný JSON; povinné
  a doporučené vlastnosti běžných typů Google podle `SeoAuditStructuredData`, včetně `@graph` a vnořených objektů;
  pravidla „aspoň N z“ v `_minimumOf`, např. `SoftwareApplication` / `WebApplication` / `MobileApplication` potřebují
  aspoň dvě z `offers`, `aggregateRating`, `applicationCategory`, `operatingSystem`, hlášeno jako
  `Typ.(a / b / …) ≥ N`; bloky zkrácené parserem se přeskočí), **odkazy** (sirotek = stránka jen ze sitemapy bez odkazu z prošlých stránek,
  hloubka nad 3, stránka bez interních odkazů).
- Obsahová pravidla (titulek, popis, struktura, sirotci, hloubka) se vyhodnocují jen u indexovatelných stránek
  (HTML 200 bez `noindex` a s canonical na sebe). Cíle odkazů, canonical a hreflang se posuzují jen u prošlých adres.
- Skóre stránky = 100 − 25 za chybu − 8 za varování − 2 za upozornění (nejméně 0); stránky blokované v robots.txt
  se nehodnotí. Skóre webu je průměr skóre hodnocených stránek.

**Běh na pozadí:**

- `SeoAuditCoordinator` (singleton tenantu) hlídá, že běží jen jeden audit, a drží živý stav (zpracováno, ve frontě,
  aktuální URL, požadavek na zastavení) pro endpoint `Progress`.
- `SeoAuditLauncher.TryStart` spustí `SeoAuditRunner.RunAsync` v `Task.Run` pod `ExecutionContext.SuppressFlow()`
  ve **vlastním scope tenantu** (`IShellHost.GetScopeAsync` + `UsingAsync`). Background tasky OrchardCore běží
  v tenantu postupně, dlouhý crawl by je jinak blokoval.
- `SeoAuditRunner` průběžně ukládá stránky (každých 25 `SaveChangesAsync` a `Detach`), na konci zapíše souhrn
  a stav; zastavení uživatelem = `Cancelled`, ukončení aplikace = `Interrupted`, výjimka = `Failed`.
- `SeoAuditBackgroundTask` (každých 15 min) označí běhy ve stavu `Running`, které v procesu neběží (restart), jako
  `Interrupted` a při `ScheduleDays > 0` spustí plánovaný audit, je-li poslední starší.

**Administrace** – `AuditController` (`[Admin]`, feature `Audit`), menu **Nástroje → Analytika → Google Search
Console → SEO audit** (`SeoAuditAdminMenu` používá `IStringLocalizer<AdminMenu>`, aby se položky sloučily):

| Akce | Popis |
| --- | --- |
| `Index` | souhrn nastavení, živý průběh, seznam běhů (View) |
| `Run(runId, tab, filter, q, p)` | výsledky běhu: skóre a počty nálezů; `tab=issues` souhrn pravidel podle oblastí (výchozí u vyhodnoceného běhu), `tab=pages` adresy s filtrem `SeoAuditPageFilter`, hledáním v URL a stránkováním po 50 (`p`, ne `page` – koliduje s Razor `@page`) |
| `Issue(runId, rule, q, p)` | stránky s nálezem pravidla (přes `SeoAuditIssueIndex`), podrobnost a související adresa, hledání, stránkování |
| `Detail(runId, url)` | detail adresy: nálezy s doporučením, odpověď a přesměrování, údaje stránky, hreflang, odkazy, JSON-LD |
| `Analyze(runId)` | POST s antiforgery, Manage; znovu vyhodnotí uložené stránky (ne u běžícího auditu), synchronně v requestu |
| `Export(runId, rule)` | CSV nálezů (jeden řádek na nález; s `rule` jen nálezy pravidla), View |
| `Start` | POST s antiforgery, Manage; spustí ruční audit |
| `Cancel` | POST s antiforgery, Manage; požádá o zastavení |
| `Progress` | JSON `{ running, processed, queued, currentUrl, … }` pro `audit.js` |

`audit.js` se každé 3 s ptá na `Progress`, text skládá z `data-template` a po skončení auditu stránku znovu načte.

- **Srovnání s předchozím během:** `Run` načte `GetPreviousAnalyzedRunAsync` (poslední vyhodnocený běh s dřívějším
  začátkem, bez ohledu na výchozí adresu) a ukáže změnu skóre a počtů, sloupec změny u pravidel (`nové` = předtím 0)
  a pravidla vyřešená od minulého běhu. Srovnává se jen na úrovni počtů (`RuleCounts`), ne po stránkách.
- **CSV** (`SeoAuditCsvExporter`): oddělovač středník, UTF-8 s BOM (Excel v české lokalizaci), CRLF. Hodnoty
  začínající `=`, `+`, `-`, `@`, tabulátorem nebo CR dostanou apostrof (ochrana proti vložení vzorce). Stránky se
  čtou po dávkách 200 (`SeoAuditQueryService.ForEachPageBatchAsync`), soubor se skládá v paměti.
- **Odkaz do editoru** (`SeoAuditContentLocator`, scoped, cache na request): adresa musí patřit tomuto webu (host
  požadavku nebo `ISite.BaseUrl`, s `www` i bez), odebere se prefix tenantu (`PathBase`), kořen se mapuje přes
  `ISite.HomeRoute["contentItemId"]`, ostatní cesty přes `IAutorouteEntries.TryGetEntryByPathAsync` (z
  `OrchardCore.ContentManagement.Abstractions`; služba je jen se zapnutým OrchardCore.Autoroute, proto se bere
  volitelně z `RequestServices`). Tlačítko vede na `OrchardCore.Contents/Admin/Edit` v novém okně; oprávnění
  k úpravě kontroluje editor.

### Indexace (feature `Indexing`)

Průběžná kontrola publikovaných stránek přes URL Inspection API (`urlInspection.index.inspect`, scope
`webmasters.readonly`, stejný klient jako Search Analytics). Modul jen čte, o indexaci nežádá; jedinou výjimkou je
volitelné odeslání sitemapy (viz Sitemapy níže).

**Nastavení** (`IndexingSettings` v site settings, editor `IndexingSettingsDisplayDriver` ve skupině
`googlesearchconsole`, tvar `IndexingSettings_Edit` v `Content:15`, oprávnění Manage):

| Vlastnost | Výchozí | Rozsah / význam |
| --- | --- | --- |
| `AutoInspect` | `false` | kontrolovat na pozadí; bez toho jen ruční spuštění |
| `DailyLimit` | 500 | 1–2 000 (`GoogleDailyQuota`, limit Googlu na property a den) |
| `RecheckDays` | 30 | 1–180, interval opakované kontroly |
| `AllowSitemapSubmit` | `false` | povolí odeslání sitemapy (`sitemaps.submit`, scope `webmasters`, servisní účet s oprávněním Úplné) |

**Data** (YesSql, migrace `IndexingMigrations`):

- `IndexingPage` – jeden dokument na položku obsahu: `ContentItemId`, typ, název, `Url`, `ContentChangedUtc`
  (max z `ModifiedUtc` a `PublishedUtc` publikované verze), `Priority` (`New`, `Changed`, `Regular`),
  `LastInspectedUtc`, `LastError` (název `GoogleSearchConsoleErrorKind` u chyby jen této adresy) a `Result`
  (`IndexingInspection`: verdikt, `coverageState`, `indexingState`, `robotsTxtState`, `pageFetchState`, `crawledAs`,
  poslední procházení, canonical Googlu a stránky, sitemapy, odkazující adresy, rich results se součty chyb
  a varování, odkaz do Search Console). Seznamy nejvýše 20 položek. `Id` je Id dokumentu (nutné kvůli YesSql).
- `IndexingPageIndex` (`ContentItemId`, `Url`, `DisplayText`, `Priority`, `LastInspectedUtc`, `Verdict`,
  `CoverageState` (nejvýše 150 znaků, anglicky z API), `HasError`) s indexy `IDX_IndexingPage_Queue` (priorita, poslední kontrola) a `IDX_IndexingPage_ContentItemId`. Sloupec
  `LastInspectedUtc` není nullable: nekontrolovaná stránka má `NeverInspected` (2000-01-01), aby dotazy fronty
  porovnávaly jen hodnoty. Migrace 2 (`UpdateFrom1Async`) přidala sloupec `CoverageState`; existující dokumenty
  se přeindexují při nejbližší synchronizaci (`IndexingState.IndexVersion < CurrentIndexVersion` → uložit všechny
  dokumenty, pak `IndexVersion` nastavit). Při další změně indexu zvýšit `CurrentIndexVersion`.
- `IndexingState` – jediný dokument (bez indexu, `Query<IndexingState>()`): den kvóty (`yyyy-MM-dd` pacifického
  času), `QuotaUsed`, `QuotaBlockedUntilUtc`, `LastSyncUtc`, `LastRunUtc`, `LastError` (+ čas).
- `IndexingSitemapReport` – jediný dokument (bez indexu): čas kontroly, `GoogleError`, `GoogleSitemaps`
  (`IndexingGoogleSitemap` ze `sitemaps.list`: cesta, druh, index, čeká, odesláno, staženo, chyby, varování, součet
  odeslaných adres), `SiteSitemaps` (`IndexingSiteSitemap`: adresa, zdroj `IndexingSitemapSource`, HTTP stav, index,
  počet adres) a porovnání (počty, `Missing` jako `IndexingSitemapPage`, `NotTracked`, oba seznamy nejvýše 500,
  adresy s jiným hostem nebo schématem). Bez migrace (dokument bez indexu).

**Synchronizace** (`IndexingPageSync`): `AutoroutePartIndex` (`Published`, bez `ContainedContentItemId`, neprázdná
cesta) + domovská stránka z `ISite.HomeRoute["contentItemId"]`, údaje z `ContentItemIndex` (`Published`, `IsIn` po
500). Adresu sestaví `IndexingAddressBuilder` bez HTTP požadavku: cesta = cesta ze `ISite.BaseUrl` (prefix
tenantu) + cesta Autoroute, domovská stránka `/`, host a schéma podle property (`SearchConsolePageAddress.Create`),
výsledek s procentovým kódováním. Bez základní URL webu stačí property typu URL prefix; u `sc-domain:` je to chyba
`BaseUrlMissing`. Změna adresy → `New`, nová publikace po poslední kontrole → `Changed`, nepublikovaná položka →
dokument se smaže. Dokumenty se procházejí ve dvou průchodech (Id, pak `GetAsync` po 500), protože se při
průchodu mažou.

**Kontroly** (`IndexingInspector`):

- Fronta: `Priority < Regular`, nebo `LastInspectedUtc` starší než `RecheckDays`, nebo chyba starší než 1 den;
  řazení podle priority a nejstarší kontroly.
- `IndexingBackgroundTask` (každých 10 min, jen s `AutoInspect`): synchronizace nejvýše jednou za hodinu, pak
  `ceil(DailyLimit / 144)` kontrol (`IndexingQuota.GetPerRunAllowance`), aby se limit rozložil do celého dne.
- Ruční `RunNow`: synchronizace a až 20 kontrol (`ManualBatchSize`) i při vypnuté automatice; `Inspect` jedné stránky.
  Obojí v rámci denního limitu.
- Kvóta: den podle pacifického času (`SearchConsoleDateRange.DataTimeZone`), počítadlo ve stavu. Odpověď
  `QuotaExceeded` zablokuje kontroly do příští půlnoci pacifického času (`GetNextReset`).
- Chyby: `Unknown` (typicky adresa mimo property) se zapíše ke stránce a pokračuje se; `InvalidCredentials`,
  `ApiNotEnabled`, `PermissionDenied`, `NotConfigured`, `Unavailable` zastaví dávku a uloží se do stavu (přehled je
  ukáže). Úspěšná kontrola chybu ve stavu smaže.
- Pauza 500 ms mezi kontrolami (Google povoluje 600 za minutu). Jazyk odpovědi je pevně `en-US`, aby šel stav
  pokrytí přeložit v `.po` (`IndexingTexts.GetCoverageState`, neznámý stav se zobrazí anglicky).
- `IndexingCoordinator` (singleton tenantu, `SemaphoreSlim`) střídá úlohu na pozadí a ruční akce; úloha nečeká,
  ruční akce čeká nejvýše 30 s.

**Administrace** – `IndexingController` (`[Admin]`, feature `Indexing`), menu **Nástroje → Analytika → Google
Search Console → Indexace** (`IndexingAdminMenu`, pozice 6):

| Akce | Popis |
| --- | --- |
| `Index(filter, q, reason, p)` | stav kvóty a poslední chyby, počty podle stavu (`IndexingSummary`), skupiny podle stavu pokrytí (`GetReasonsAsync`: jen index, seskupení v paměti, mimo index nahoře, pak podle počtu), seznam stránek s filtrem `IndexingPageFilter`, filtrem důvodu (`CoverageState`), hledáním v adrese a názvu a stránkováním po 50 (View) |
| `Detail(contentItemId)` | celý výsledek poslední kontroly: stav, `indexingState`, `robotsTxtState`, `pageFetchState`, `crawledAs`, canonical stránky a Googlu s upozorněním na nesoulad (`IndexingTexts.HasCanonicalMismatch`: canonical Googlu proti canonicalu stránky, bez něj proti adrese stránky; porovnání bez ohledu na velikost písmen schématu a hosta a na koncové lomítko cesty), sitemapy, odkazující adresy, rich results; tlačítko kontroly jen s Manage, konfigurací a zbývající kvótou. Nesledovaná položka → 404 |
| `RunNow` | POST s antiforgery, Manage; synchronizace a kontrola dávky |
| `Sync` | POST s antiforgery, Manage; jen synchronizace |
| `Inspect(contentItemId, filter, q, reason, p, toDetail)` | POST s antiforgery, Manage; kontrola jedné stránky, návrat na stejný filtr, nebo na detail (`toDetail`) |
| `Sitemaps` | záložka Sitemapy: report poslední kontroly (View, `IndexingSitemapsViewModel`) |
| `RefreshSitemaps` | POST s antiforgery, Manage; kontrola sitemap |
| `SubmitSitemap(url)` | POST s antiforgery, Manage; odeslání sitemapy (jen s `AllowSitemapSubmit`) |

Záložky Stránky / Sitemapy vykresluje `Views/Indexing/_Tabs.cshtml` (model = název aktivní akce).

**Sitemapy** (`IndexingSitemapService`, scoped):

- Kontrola (`RefreshNowAsync` ručně, `RunScheduledAsync` z `IndexingBackgroundTask` jednou za `RefreshInterval` = 1 den,
  jen s `AutoInspect`) běží pod `IndexingCoordinator`. Nečerpá kvótu URL Inspection API.
- Search Console: `sitemaps.list` (klient jen pro čtení); chyba se uloží do `GoogleError` a kontrola webu pokračuje.
- Web: adresa domovské stránky z `IndexingAddressBuilder` (bez ní `BaseUrlMissing`). Zdroje sitemap: `Sitemap:`
  v `/robots.txt` na kořeni hostu (OrchardCore.Sitemaps je tam uvádí), sitemapy ze Search Console na stejném hostu,
  bez záznamu v robots.txt `sitemap.xml` u domovské stránky (prefix tenantu). Indexy sitemap se rozbalují; nejvýše 50
  souborů a 100 000 adres (`LimitReached`). Soubory `.gz` se rozbalí. Parser `SitemapParser` a `RobotsTxtRules`
  sdílí se SEO auditem (bez závislosti na feature Audit). Pojmenovaný HTTP klient `IndexingSitemapService.HttpClientName`
  (timeout 30 s, přesměrování povolená, dekomprese).
- Porovnání se sledovanými stránkami jen z `IndexingPageIndex` (`QueryIndex`). Klíč = cesta bez procentového
  kódování a lomítka na konci + dotaz, bez ohledu na velikost písmen; schéma a host se neporovnávají, adresy s jiným
  hostem nebo schématem než domovská stránka se počítají zvlášť.
- Odeslání (`SubmitAsync`): jen s `AllowSitemapSubmit`, jen adresa z posledního reportu (sitemapa webu, která není
  z indexu, nebo už odeslaná sitemapa), `sitemaps.submit` přes `GetWriteClientAsync`; potom se obnoví seznam ze
  Search Console. `PermissionDenied` má vlastní hlášku (oprávnění Úplné).

Stav indexace jedné stránky vykresluje sdílený partial `Views/Shared/_IndexingStatus.cshtml` (model `IndexingPage`,
`@inject IndexingTexts`, takže se smí vykreslit jen se zapnutou feature). Používá ho panel v editoru obsahu a detail
adresy SEO auditu (`Views/Audit/Detail.cshtml`: služba volitelně z `Context.RequestServices`, jen když
`SeoAuditContentLocator` najde položku). Přehled indexace vede z názvu stránky na `Detail`.

### Rychlost stránek (feature `PageSpeed`)

Měření vybraných stránek přes PageSpeed Insights API v5 (`GET https://www.googleapis.com/pagespeedonline/v5/runPagespeed`,
`strategy=MOBILE|DESKTOP`, kategorie PERFORMANCE, ACCESSIBILITY, BEST_PRACTICES, SEO, `locale` = výchozí kultura webu
přes volitelnou `ILocalizationService`, jinak `en`). Nepoužívá servisní účet ani Search Console; potřebuje jen veřejně
dostupné stránky. Klíč jde v hlavičce `X-Goog-Api-Key`, ne v URL (nedostane se do logů HTTP klienta). Bez klíče se volá
anonymně s velmi nízkým limitem.

**Nastavení** (`PageSpeedSettings` v site settings, editor `PageSpeedSettingsDisplayDriver` ve skupině
`googlesearchconsole`, tvar `PageSpeedSettings_Edit` v `Content:20`, oprávnění Manage):

| Vlastnost | Výchozí | Rozsah / význam |
| --- | --- | --- |
| `ApiKey` | – | šifrovaný `PageSpeedApiKeyProtector` (Data Protection, purpose `PV.GoogleSearchConsoleModule.PageSpeedApiKey`, prefix `protected:`); do formuláře se nevrací, prázdné pole klíč ponechá, `RemoveApiKey` ho smaže; nejvýše 200 znaků bez mezer |
| `Pages` | – | řádky `adresa` nebo `Název \| adresa`; relativní `/cesta` se připojí k `ISite.BaseUrl`; nejvýše `MaxPages` = 20; prázdné = domovská stránka (jen s BaseUrl). Parser `PageSpeedPages.Parse` (validace v driveru s číslem řádku) |
| `ScheduleDays` | 7 | 0 = jen ručně, jinak 1–30 dní |
| `KeepDays` | 400 | 30–730, starší měření se po běhu mažou (dávky po `Take`) |

**Data:** dokument `PageSpeedMeasurement` na jedno měření (stránka × zařízení), index `PageSpeedMeasurementIndex`
(`Url` 2048, `Strategy`, `MeasuredUtc`, `PerformanceScore` s -1 pro chybějící, `HasError`), migrace 1 s indexem
`IDX_PageSpeedMeasurement_Time`. Uloží se skóre čtyř kategorií (0–100), laboratorní metriky (LCP, CLS, TBT, FCP, Speed
Index), data CrUX za stránku (`loadingExperience`, jen bez `origin_fallback`) a za web (`originLoadingExperience`): p75
a kategorie FAST/AVERAGE/SLOW pro LCP, INP, CLS (API vrací ×100), FCP a TTFB; a nejvýše 10 příležitostí
(audity s `details.overallSavingsMs` > 0, seřazené podle úspory). Chyba měření se uloží jako záznam s `Error`
(název `PageSpeedErrorKind`) a `ErrorDetail`. Stav posledního běhu je jediný dokument `PageSpeedState`.

**Běh:**

- `PageSpeedRunner.RunAsync` měří postupně všechny stránky pro mobil i počítač s pauzou 1 s; každé měření se uloží
  hned, takže zastavení nebo restart nepřijde o hotové výsledky. Timeout HTTP klienta `PageSpeedClient.HttpClientName`
  je 120 s (Lighthouse běží typicky 15–40 s).
- Chyby `InvalidKey`, `ApiNotEnabled` a `QuotaExceeded` (`PageSpeedException.StopsRun`) běh ukončí a uloží se do
  `PageSpeedState.LastError` (přehled je ukáže); `PageFailed` (runtimeError Lighthouse), `Unavailable` (timeout, 5xx)
  a `Unknown` se zapíšou ke stránce a pokračuje se.
- `PageSpeedCoordinator` (singleton tenantu) drží zámek „běží jen jedno měření“, živý průběh a zrušení.
  `PageSpeedLauncher` spustí ruční běh v novém scope shellu (`IShellHost.GetScopeAsync`, `Task.Run` bez toku
  `ExecutionContext`), stejně jako SEO audit.
- Po měřeních (jen s API klíčem a pokud běh neskončil na `InvalidKey`/`ApiNotEnabled`) `RefreshCruxAsync` načte
  CrUX History API (`POST https://chromeuxreport.googleapis.com/v1/records:queryHistoryRecord`, `url` nebo `origin`,
  `formFactor` PHONE/DESKTOP, metriky LCP, INP, CLS, FCP, TTFB) pro každou stránku a každý origin, obojí pro mobil
  i počítač, s pauzou 500 ms. Výsledek (p75 po týdenních 28denních obdobích, výchozích 25) jde do jediného dokumentu
  `PageSpeedCruxHistoryStore` (slovník podle `PageSpeedCruxHistory.MakeKey`). Historie novější než
  `CruxRefreshInterval` (3 dny) se přeskočí, historie stránek odebraných z nastavení se smažou. Odpověď 404 = `NoData`.
  Chyby klíče, API a kvóty načítání ukončí a uloží se do `PageSpeedState.CruxError` (přehled a detail je ukážou),
  jiné chyby se zapíšou k historii (starší data zůstanou) a zkusí se při příštím běhu. Chyby klasifikuje sdílená
  `PageSpeedClient.Classify`, texty `PageSpeedTexts.GetCruxErrorMessage`.
- `PageSpeedBackgroundTask` (`25 * * * *`) spustí běh, když `IsDueAsync`: plán zapnutý a od posledního běhu uplynul
  nastavený počet dní (tolerance 1 h). Bez předchozího běhu se měří do hodiny po zapnutí feature.

**Administrace** – `PageSpeedController` (`[Admin]`, feature `PageSpeed`), menu **Nástroje → Analytika → Google Search
Console → Rychlost stránek** (`PageSpeedAdminMenu`, pozice 7):

| Akce | Popis |
| --- | --- |
| `Index` | stav posledního běhu a plán, průběh běžícího měření, tabulka stránek z nastavení s posledním úspěšným měřením pro mobil a počítač (`PageSpeedQueryService.GetOverviewAsync`) (View) |
| `Compare(strategy)` | srovnání stránek: poslední úspěšné měření každé stránky, příležitosti společné aspoň dvěma stránkám (podle `Id` auditu, řazené podle počtu stránek a největší úspory) (View) |
| `Detail(url, strategy)` | laboratorní test, CrUX stránky a webu, grafy vývoje CrUX (období stránky a webu spojená podle data) a laboratorních skóre, příležitosti a historie posledních 20 měření; bez měření prázdný stav (View) |
| `Progress` | JSON `{ running, done, total, currentUrl }` pro `pagespeed.js` (View) |
| `Run` | POST s antiforgery, Manage; spustí měření, bez stránek jen upozornění |
| `Cancel` | POST s antiforgery, Manage; zastaví po aktuální stránce |

Grafy kreslí `pagespeed-charts.js` (závislost Chart.js): každý `<canvas data-gsc-pagespeed-chart="id">` má data
v `<script type="application/json" id="id">` (`kind` line/bar, `unit` ms/cls/score, `labels`, `yMax`, `datasets`
s `threshold` pro přerušované čáry prahů). Sloupcový graf je vodorovný a výšku kontejneru nastavuje skript podle
počtu stránek. Data serializuje `JsonSerializer` (escapuje `<`, `>`, `&`).

Hodnocení a formátování metrik je v `PageSpeedTexts` (prahy Googlu: LCP 2,5/4 s, INP 200/500 ms, CLS 0,1/0,25,
FCP 1,8/3 s, TTFB 0,8/1,8 s; TBT 200/600 ms podle Lighthouse; skóre 90/50).

### Historie metrik (feature `History`)

Search Console uchovává data 16 měsíců. Feature ukládá denní souhrn webu natrvalo, aby šlo srovnávat delší období.

**Data:** dokument `SearchConsoleDailyMetric` na den a property (`Property`, `Date`, `Clicks`, `Impressions`,
`Position`, `UpdatedUtc`), index `SearchConsoleDailyMetricIndex` (`Property` 255, `Date`), migrace 1 s indexem
`IDX_SearchConsoleDailyMetric_Date`. Property je `SiteUrl` z nastavení; historie různých property se nemíchá a po změně
property zůstane stará v databázi. Stav je jediný dokument `SearchConsoleHistoryState` (poslední úspěch, pokus, chyba,
property). Data se nemažou.

**Měsíční snímky:** dokument `SearchConsoleMonthlySnapshot` na property, měsíc a dimenzi (`page`, `query`) s nejvýše
`MaxRows` (500) řádky s nejvíce kliknutími (`Key`, `Clicks`, `Impressions`, `Position`) a příznakem `IsTruncated`; index
`SearchConsoleMonthlySnapshotIndex` (`Property`, `Month`, `Dimension`, migrace 2 s indexem
`IDX_SearchConsoleMonthlySnapshot_Month`). Po denních datech `SyncSnapshotsAsync` uloží chybějící snímky ukončených
měsíců, které celé leží v dosahu 16 měsíců a končí nejpozději posledním dnem s finálními daty (první synchronizace
asi 30 dotazů); každý snímek se uloží hned. Chyba API při snímcích nechá denní data uložená, zapíše `LastError`
a snímky se doplní příště.

**Synchronizace** (`SearchConsoleHistoryService.SyncAsync`, zámek `SearchConsoleHistoryCoordinator`, ruční čeká
nejvýše 30 s): jeden dotaz `QueryRowsAsync` s dimenzí `date`, typ Web, `dataState = final`, konec
`SearchConsoleDateRange.ForLastDays(1).End` (dnes − 3 dny). Bez uložených dat začíná `BackfillMonths` (16) měsíců
zpátky, jinak `RefreshDays` (7) dní před posledním uloženým dnem; existující dny se přepíšou. Chyba API se uloží jako
lokalizovaná hláška (`IGoogleSearchConsoleErrorLocalizer`) do `LastError`. `HistoryBackgroundTask` (`20 * * * *`)
synchronizuje, když je Search Console nastavená a od posledního pokusu uplynulo `SyncInterval` (20 h), nebo se změnila
property.

**Souhrny** (`Aggregate`): po měsících nebo letech součet kliknutí a zobrazení, CTR = kliknutí / zobrazení, pozice
vážená zobrazeními; `IsPartial`, když období nemá data za všechny dny.

**Administrace** – `HistoryController` (`[Admin]`, feature `History`), menu **Nástroje → Analytika → Google Search
Console → Historie** (`HistoryAdminMenu`, pozice 4.5):

| Akce | Popis |
| --- | --- |
| `Index(dimension, month, compare)` | uložený rozsah, stav, roky a měsíce s meziroční změnou, grafy kliknutí a zobrazení po měsících (`pagespeed-charts.js`, jednotka `count`), srovnání snímků dvou měsíců (`yyyy-MM`; výchozí nejnovější a stejný měsíc o rok dříve, jinak předchozí uložený; 50 řádků podle kliknutí v hlavním měsíci) (View) |
| `Sync` | POST s antiforgery, Manage; hned načte nové dny, notifikace s počtem |

**Srovnání období:** `AdminController.Comparison` po načtení dat volá `ApplyHistoryAsync`. Když srovnávané období začíná
před 16 měsíci (`ComparisonStartsBeforeRetention`), typ je Web, bez filtru značky a feature History je zapnutá (služba
volitelně z `RequestServices`), nahradí `Previous` součtem uložených dní (`TryGetTotalsAsync`, jen když jsou uložené
všechny dny období; pozice vážená zobrazeními) a nastaví `PreviousFromHistory` (modrá hláška místo varování). Tabulky
dotazů a stránek se nemění.

### Názvy zemí a zařízení

Search Console vrací zařízení jako `DESKTOP`/`MOBILE`/`TABLET` a země jako ISO 3166-1 alpha-3 malými písmeny (`cze`).
`SearchConsoleDisplayNames` (scoped):

- `GetDeviceName` překládá zařízení přes `.po`,
- `GetCountry` převede kód přes `RegionInfo` na anglický název a kód alpha-2 (slovník se sestaví jednou ze
  specifických kultur .NET). Neznámý kód vrátí velkými písmeny.

.NET neumí název země přeložit do jazyka uživatele (`RegionInfo.DisplayName` se řídí jazykem systému). Šablona proto
vypíše `<span data-gsc-region="CZ">Czechia</span>` a `region-names.js` text nahradí přes `Intl.DisplayNames` podle
`<html lang>`. Bez JavaScriptu zůstane anglický název.

### SEO úkoly (feature `SeoTasks`)

Spojuje výsledky ostatních feature do úkolů. Zdroje se získávají přes `IServiceProvider.GetService` (`SeoAuditQueryService`,
`SeoAuditRuleTexts`, `IndexingQueryService`, `PageSpeedQueryService`), takže feature nemá na Audit, Indexing ani PageSpeed
závislost v manifestu a vypnutý zdroj se prostě nepoužije.

**Data:** dokument `SeoTask` na jeden problém × jednu stránku (a u rychlosti × zařízení), index `SeoTaskIndex`
(`Key` 64, `Source`, `Code` 100, `Severity`, `Status`, `Impact`, `Url` 2048, `PageTitle` 500, `FirstSeenUtc`), migrace 1
s indexy `IDX_SeoTask_Key` a `IDX_SeoTask_Status`. Klíč je SHA-256 z `zdroj|kód|zařízení|adresa malými písmeny`
(`SeoTaskScoring.MakeKey`). Jediný dokument `SeoTaskState` drží čas přepočtu, skóre a jeho složky, příznaky návštěvnosti
a historii skóre (jeden bod za den, nejvýše 180).

**Sběr** (`SeoTaskCollector.CollectAsync`):

| Zdroj | Problémy | Závažnost |
| --- | --- | --- |
| Audit | nálezy posledního vyhodnoceného běhu (`ForEachPageBatchAsync`), kód = `Id` pravidla | Error / Warning / Notice podle pravidla |
| Indexing | stránky `NotIndexed` (`indexing-not-indexed`) a `Failed` (`indexing-inspection-failed`), po dávkách 500 | Warning / Notice |
| PageSpeed | poslední úspěšné měření stránky a zařízení: CWV návštěvníků SLOW / AVERAGE (`speed-cwv-poor`, `speed-cwv-needs-improvement`); bez dat návštěvníků skóre výkonu < 50 / 50–89 (`speed-lab-poor`, `speed-lab-needs-improvement`) | Error / Warning, resp. Warning / Notice |

Návštěvnost: `QueryRowsAsync` s dimenzí `page` za `TrafficDays` = 28 dní (nejvýše 25 000 řádků), párování přes
`SeoTaskScoring.TrafficKey` (host bez `www`, dekódovaná cesta bez koncového lomítka, dotaz, malá písmena). Bez nastavené
Search Console `null` (řazení jen podle závažnosti), při `GoogleSearchConsoleException` se ponechají předchozí hodnoty
úkolů a nastaví `SeoTaskState.TrafficFailed`.

**Dopad** = váha závažnosti (Error 10, Warning 4, Notice 1) × (1 + log10(1 + zobrazení)) × 10, zaokrouhleno
(`SeoTaskScoring.GetImpact`). **Skóre** (`Combine`) = vážený průměr dostupných složek: audit 40 (skóre posledního
vyhodnoceného běhu), indexace 30 (procento stránek v indexu ze zkontrolovaných), rychlost 30 (průměr přes stránky
a zařízení: CWV FAST 100, AVERAGE 50, SLOW 0, jinak skóre výkonu Lighthouse). Chybějící složky se vynechají.

**Přepočet** (`SeoTaskService.RefreshAsync`, zámek `SeoTaskCoordinator`; ruční přepočet čeká nejvýše 30 s, jinak
hláška „právě se přepočítávají“):

- porovnávají se jen zdroje, které se v tomto přepočtu sebraly (`CollectedSources`); úkoly vypnutého zdroje zůstanou beze změny,
- nový problém → `Open`; problém u `Resolved` úkolu → `Open` (`Reopened = true`, pokud ho vyřešil uživatel); `Open` úkol
  bez problému → `Resolved` s `AutoResolved = true`; `Ignored` se nemění (jen aktualizuje údaje problému a návštěvnost),
- `Resolved` úkoly bez problému starší než `ResolvedRetention` (180 dní) se smažou.

`SeoTaskBackgroundTask` (`45 * * * *`) přepočítá, když od posledního přepočtu uplynulo `RefreshInterval` (6 h),
nebo když je čas na týdenní e-mail (pak po přepočtu e-mail odešle). Přepočet nespouští audit, kontrolu indexace
ani měření, jen čte jejich poslední výsledky.

**Nastavení** (`SeoTaskSettings` v site settings, editor `SeoTaskSettingsDisplayDriver` ve skupině
`googlesearchconsole`, tvar `SeoTaskSettings_Edit` v `Content:25`, oprávnění Manage): `WeeklyEmailEnabled`,
`Recipients` (adresy oddělené čárkou, středníkem nebo řádkem, `ParseRecipients` přes `MailAddress.TryCreate`, jen holá
adresa s tečkou v doméně, nejvýše `MaxRecipients` = 20; při zapnutém e-mailu aspoň jedna), `DayOfWeek` (výchozí pondělí).

**Týdenní e-mail** (`SeoTaskReportService`): `IsDueAsync` = zapnuto, aspoň jeden příjemce, místní čas webu
(`ILocalClock`) je nastavený den po `SendHour` (7:00) a od posledního pokusu (`SeoTaskState.LastEmailAttemptUtc`)
uplynulo aspoň 6 dní; i neúspěšný pokus se tedy opakuje až za týden (ruční odeslání ne). `SendAsync` drží zámek
`SeoTaskCoordinator` (stav ukládá přepočet i odeslání), texty vykresluje ve výchozí kultuře webu (`CultureScope`,
volitelná `ILocalizationService`) a HTML skládá s inline styly a `HtmlEncoder`. Obsah: skóre a složky, změna skóre
proti bodu historie z doby před 7 dny, počty otevřených úkolů, nové otevřené úkoly za 7 dní (`FirstSeenUtc`) a 10
otevřených s největším dopadem, srovnání návštěvnosti `ISearchConsoleAnalysisService.GetComparisonAsync` (7 dní,
předchozí období, 5 stránek s poklesem kliknutí; bez Search Console se vynechá, chyba API jen poznámka). Odkaz do
administrace se skládá ze `ISite.BaseUrl` a `AdminOptions.AdminUrlPrefix` (bez BaseUrl chybí). `IEmailService` je
volitelná služba (OrchardCore.Email); bez ní se e-mail neodešle a nastavení i souhrnná stránka to ukážou. Výsledek
a chyba se zapíšou do `SeoTaskState.LastEmailUtc`, `LastEmailError`.

**Export** (`SeoTaskCsvExporter`): úkoly podle filtru po dávkách 500 seřazené podle dopadu; středník, UTF-8 s BOM,
data ve tvaru `yyyy-MM-dd HH:mm` (UTC), buňky začínající `=`, `+`, `-`, `@` se zneškodní apostrofem.

**Administrace** – `SeoTasksController` (`[Admin]`, feature `SeoTasks`), menu **Nástroje → Analytika → Google Search
Console → SEO úkoly** (`SeoTasksAdminMenu`, pozice 8):

| Akce | Popis |
| --- | --- |
| `Index(status, source, severity, q, p)` | skóre a složky, graf vývoje skóre (`pagespeed-charts.js`), počty, filtr (`status` = open / resolved / ignored / all), seznam po 50 seřazený podle `Impact` sestupně s odkazy na detail ve zdrojové feature (jen když je zapnutá) (View) |
| `Refresh` | POST s antiforgery, Manage; přepočet a notifikace s počty nových, znovu otevřených a vyřešených |
| `SetStatus(id, newStatus, …)` | POST s antiforgery, Manage; Open / Resolved / Ignored, uloží kdo a kdy; vrátí se se stejným filtrem a stránkou |
| `Export(status, source, severity, q)` | CSV úkolů podle filtru (View) |
| `SendReport` | POST s antiforgery, Manage; hned odešle týdenní souhrn (i při vypnutém pravidelném odesílání), notifikace s výsledkem |

## 8. Skripty, styly a Resource Manager

| Prostředek | Soubor | Závislost |
| --- | --- | --- |
| `PV.GoogleSearchConsoleModule.ChartJs` | `lib/chart.js/chart.umd.min.js` (4.4.7); CDN jsDelivr se SRI jen při „Use CDN“ | – |
| `PV.GoogleSearchConsoleModule.Dashboard` | `js/dashboard.js` | ChartJs |
| `PV.GoogleSearchConsoleModule.Settings` | `js/settings.js` | – |
| `PV.GoogleSearchConsoleModule.RegionNames` | `js/region-names.js` | – |
| `PV.GoogleSearchConsoleModule.ContentPanel` | `js/content-panel.js` | – |
| `PV.GoogleSearchConsoleModule.Audit` | `js/audit.js` | – |
| `PV.GoogleSearchConsoleModule.PageSpeed` | `js/pagespeed.js` | – |
| `PV.GoogleSearchConsoleModule.PageSpeedCharts` | `js/pagespeed-charts.js` (grafy rychlosti, SEO skóre a historie) | ChartJs |
| `PV.GoogleSearchConsoleModule.Styles` | `css/search-console.css` | – |

Šablony je vkládají přes `<script asp-name="…" at="Foot">` a `<style asp-name="…">`. Názvy jsou konstanty
v `ResourceManagementOptionsConfiguration`. Modul nemá inline skripty ani styly; konfigurace a texty pro JavaScript
jdou přes `data-*` atributy a vkládají se přes `textContent`. Výjimkou je panel v editoru obsahu, který vkládá
hotový HTML fragment ze serveru (kap. 7). Skripty nejsou v `bundleconfig.json`, nic se
neminifikuje. Při přechodu na jinou verzi Chart.js vyměnit lokální soubor, URL CDN i SRI hash.

## 9. Oprávnění a menu

| Oprávnění | Název v UI | Chrání |
| --- | --- | --- |
| `ManageGoogleSearchConsole` | Spravovat Google Search Console | editor nastavení (i SEO auditu), test připojení, odkaz do nastavení ve widgetu, spuštění, zastavení a nové vyhodnocení SEO auditu, ruční kontrola a synchronizace indexace, kontrola a odeslání sitemap, spuštění a zastavení měření rychlosti, přepočet a změna stavu SEO úkolů, ruční odeslání souhrnu, aktualizace historie |
| `ViewGoogleSearchConsole` | Zobrazit Google Search Console | dashboard, příležitosti, srovnání, kanibalizace, detail, `GetDashboardData`, widget, panel v editoru obsahu, přehled a výsledky SEO auditu, přehled indexace, sitemapy, přehled a detail rychlosti stránek, SEO úkoly a jejich export, historie; implikuje ho Manage |

Obě má stereotyp Administrator. `View` je implikované oprávněním `Manage` (`ImpliedBy`): kdo smí nastavení spravovat, smí vidět i data. Stránku Nastavení
navíc hlídá OrchardCore vlastním oprávněním skupin nastavení, samotné `ManageGoogleSearchConsole` na ni nestačí.

Menu: **Nástroje → Analytika → Google Search Console → Přehled / Příležitosti / Srovnání / Kanibalizace / SEO audit / Historie / SEO audit / Indexace / Rychlost stránek / SEO úkoly** (Historie a poslední čtyři jen s feature History, Audit, Indexing, PageSpeed, resp. SeoTasks) a **Nastavení → Integrace → Google Search Console**
(ikona z `NavigationItemText-googleSearchConsoleSettings.Id.cshtml`).

## 10. Známá omezení a rozhodnutí

- Cache je jen v paměti procesu (kap. 5).
- Šifrovaný klíč je vázaný na Data Protection klíče tenantu (kap. 3).
- Období končí 3 dny před dneškem, s čerstvými daty den před dneškem (dnešek by měl jen zlomek dat).
- Search Console uchovává data 16 měsíců, proto je horní mez období 480 dní.
- Tabulky ukazují jen prvních 10 řádků (widget 8); API vrací řádky seřazené podle kliknutí.
- Analýzy berou jen 5 000 dotazů a stránek s nejvíce kliknutími. Nízké CTR se počítá po stránkách: pozice stránky je
  průměr přes všechny její dotazy, takže stránku s mnoha dotazy z 2. strany nemusí zachytit.
- Křivka očekávaného CTR je orientační oborový průměr, nezohledňuje značkové dotazy ani prvky stránky výsledků.
- API může vynechat anonymizované dotazy (ochrana soukromí), součty po dotazech a s filtrem značky proto bývají nižší než celkové.
- Srovnání páruje jen nejlepších 5 000 dotazů a stránek každého období (viz `IsTruncated`). Meziroční srovnání delších
  období narazí na 16měsíční historii Search Console.
- Režim srovnání a čerstvá data se při přechodu mezi Srovnáním a ostatními záložkami nepřenáší.
- Panel v editoru ukazuje data publikované adresy. Po změně adresy (Autoroute) vidí Google novou adresu až po
  opětovném procházení, starou adresu panel nenajde. Stránky bez Autoroute (`/Contents/ContentItems/…`) panel nemá.
- Kanibalizace vychází jen ze 50 000 kombinací dotaz × stránka s nejvíce kliknutími a nezná záměr stránek: dvě stránky
  na různé záměry (např. produkt a návod) se mohou objevit, i když jde o správný stav.
- SEO audit: živý stav a zámek „běží jen jeden audit“ jsou v paměti procesu (`SeoAuditCoordinator`). Na více
  serverech může každý server spustit vlastní audit a průběh vidí jen server, který audit spustil. Po restartu se
  rozběhnutý audit nedokončí, background task ho do 15 minut označí jako `Interrupted`.
- SEO audit nespouští JavaScript: obsah vykreslený až v prohlížeči nevidí. Prochází jen stejný host (s `www` i bez)
  a jen odkazy `<a href>`; formuláře ani odkazy z JavaScriptu nesleduje.
- Pravidla auditu jsou heuristiky: délky titulků a popisů se počítají ve znacích (Google řeže podle šířky v pixelech),
  kontrola strukturovaných dat zná jen vybrané typy a vlastnosti a nekontroluje hodnoty. Hreflang a cíle odkazů
  se posuzují jen v rámci prošlých adres (při dosaženém limitu stránek nejsou úplné).
- Nové vyhodnocení (`Analyze`) běží synchronně v requestu; u velkých běhů (tisíce stránek) trvá řádově sekundy.
- Odkaz do editoru najde jen položky s Autoroute a domovskou stránku; položky s vlastní trasou jiného modulu ne.
  Hledá podle aktuálních tras, po změně adresy už starou adresu z běhu nenajde.
- Panel editoru ukazuje nálezy jen z posledního vyhodnoceného běhu; položka, kterou audit neprošel (limit, mimo
  odkazy a sitemapu), nálezy nemá.
- Indexace: zámek a počítadlo kvóty jsou na jednom serveru; na více serverech se kontroly mohou překrývat a denní
  limit modulu se může překročit (Google pak vrátí `QuotaExceeded`). Kvótu Googlu sdílí všechny nástroje, které
  volají API pro stejnou property, modul o jejich čerpání neví.
- Indexace sleduje jen publikované položky s Autoroute a domovskou stránku; adresy z jiných modulů (seznamy,
  stránky s vlastní trasou) ne. Adresa se skládá ze základní URL webu a cesty, nevolá `IUrlHelper`, takže vlastní
  úpravy tras (např. jiný prefix) nezná.
- Stav pokrytí z Googlu se překládá jen u známých textů; Google může texty změnit bez ohlášení.
- Kontrola sitemap stahuje sitemapy vlastního webu na veřejné adrese; server se tedy musí umět připojit sám k sobě
  (za proxy nebo na vývojovém počítači to selže). Porovnání vidí jen sitemapy z robots.txt, ze Search Console
  a `sitemap.xml`, nejvýše 50 souborů a 100 000 adres; textové sitemapy a RSS nečte.
- Odeslání sitemapy žádá scope `webmasters` (zápis); servisní účet potřebuje v Search Console oprávnění Úplné.
- Rychlost stránek: zámek a průběh měření jsou v paměti procesu (`PageSpeedCoordinator`), na více serverech se běhy
  mohou překrývat. Po restartu se rozběhnuté měření nedokončí (hotová měření zůstanou), další proběhne podle plánu.
- Laboratorní skóre Lighthouse kolísá mezi měřeními o několik bodů; data CrUX jsou klouzavý průměr 28 dní a Google
  je má jen pro stránky s dostatečnou návštěvností z Chromu. Měřit lze jen stránky dostupné z internetu.
- CrUX History API vyžaduje API klíč a zapnuté Chrome UX Report API v projektu klíče; bez něj chybí jen grafy vývoje.
  Body jsou týdenní 28denní klouzavá období, změna webu se v nich projeví až za několik týdnů.
- Srovnání stránek seskupuje příležitosti podle `Id` auditu Lighthouse; společná příležitost nemusí mít na všech
  stránkách stejnou příčinu.
- Texty příležitostí (`Opportunities`) dodává Google v jazyce `locale`; neukládají se jejich podrobnosti (seznam
  souborů), jen název, souhrn a úspora.
- SEO úkoly: zámek přepočtu je v paměti procesu (`SeoTaskCoordinator`), na více serverech se přepočty mohou překrývat.
  Úkoly odrážejí jen poslední výsledky zdrojů; vyřešení se ověří až po novém auditu, kontrole nebo měření.
  Návštěvnost se páruje jen podle adresy stránky (bez kanonizace), adresy s jiným tvarem v GSC dostanou nulu.
  Skóre je orientační vlastní metrika modulu, ne hodnota Googlu.
- Týdenní e-mail se plánuje jen na jednom serveru (zámek v paměti); na více serverech může přijít víckrát. Neúspěšný
  automatický pokus se opakuje až za týden, mezitím jde souhrn odeslat ručně.
- Historie metrik obsahuje denní souhrn webu pro typ Web a měsíční snímky jen 500 nejlepších stránek a dotazů (bez zemí,
  zařízení a filtru značky) a začíná nejvýše 16 měsíců před prvním zapnutím; starší data Google nevydá. Snímek se
  pořizuje jednou po skončení měsíce a později se neaktualizuje. Zámek synchronizace je v paměti procesu.
- Zprávy v logu jsou česky.

## 11. Lokalizace

Český překlad je `Localization/cs/PV.GoogleSearchConsoleModule.cs.po`. Pro použití ho zkopírujte do složky
`Localization/cs/` hostitelské aplikace (po každé změně znovu). Texty v kódu a views jsou anglické `msgid` s kontextem (`msgctxt`) podle typu nebo view,
například:

- `PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleErrorLocalizer` – hlášky chyb API,
- `PV.GoogleSearchConsoleModule.Services.GoogleSearchConsoleSettingsValidator` – validace nastavení,
- `PV.GoogleSearchConsoleModule.Drivers.GoogleSearchConsoleSettingsDisplayDriver` – notifikace po uložení,
- `PV.GoogleSearchConsoleModule.Views.GoogleSearchConsoleSettings.Edit` – editor nastavení,
- `PV.GoogleSearchConsoleModule.Services.SearchConsoleDisplayNames` – názvy zařízení a typů vyhledávání,
- `PV.GoogleSearchConsoleModule.Views.Admin._Toolbar` – filtr,
- `PV.GoogleSearchConsoleModule.Views.Shared._SectionTabs` – společný řádek záložek,
- `PV.GoogleSearchConsoleModule.Views.Admin.Opportunities` – záložka Příležitosti,
- `PV.GoogleSearchConsoleModule.Views.Admin.Comparison`, `…Views.Admin._ComparisonTable` – záložka Srovnání,
- `PV.GoogleSearchConsoleModule.Views.Admin._FilterNotice` – upozornění na filtry,
- `…Views.Admin.Detail`, `…Views.Admin.Cannibalization`, `…Views.Admin._OverviewChart` – detail, kanibalizace, graf,
- `…Views.GoogleSearchConsoleContentPanel`, `…Views.ContentPanel.Index`, `…Controllers.ContentPanelController` – panel v editoru obsahu,
- `…Audit.SeoAuditSettingsDisplayDriver`, `…Controllers.AuditController`, `…Views.SeoAuditSettings.Edit`,
  `…Views.Audit.Index`, `…Views.Audit.Run`, `…Views.Audit.Issue`, `…Views.Audit.Detail`, `…Audit.Services.SeoAuditRuleTexts`
  (názvy a doporučení pravidel), `…Audit.Services.SeoAuditCsvExporter` (záhlaví CSV) – SEO audit; položka menu je
  v kontextu `…AdminMenu`; nálezy v panelu editoru jsou v `…Views.ContentPanel.Index`,
- `…Views.IndexingSettings.Edit`, `…Views.Indexing.Index`, `…Controllers.IndexingController`,
  `…Indexing.Services.IndexingTexts` (stavy, stavy pokrytí a hodnoty výčtů URL Inspection API), `…Views.Indexing.Detail`,
  `…Views.Shared._IndexingStatus`, `…Views.Indexing.Sitemaps`, `…Views.Indexing._Tabs` – indexace; položka menu v `…AdminMenu`, nadpis „Indexing in Google“
  v `…Views.ContentPanel.Index` a `…Views.Audit.Detail`,
- `…PageSpeed.PageSpeedSettingsDisplayDriver`, `…Views.PageSpeedSettings.Edit`, `…Controllers.PageSpeedController`,
  `…Views.PageSpeed.Index`, `…Views.PageSpeed.Detail`, `…Views.PageSpeed.Compare`, `…Views.PageSpeed._Tabs`,
  `…PageSpeed.Services.PageSpeedTexts` (zařízení, hodnocení, chyby PageSpeed Insights i CrUX), `…Views.Shared._PageSpeedStatus`
  – rychlost stránek; nadpis „Page speed“ v `…Views.ContentPanel.Index`, druh widgetu v `…Widgets.GoogleSearchConsoleWidgetPartDisplayDriver`,
  `…Views.GoogleSearchConsoleWidgetPart.Edit` a `…Views.GoogleSearchConsoleWidget`; položka menu v `…AdminMenu`,
- `…Controllers.SeoTasksController`, `…Views.SeoTasks.Index`, `…SeoTasks.Services.SeoTaskTexts` (názvy, doporučení,
  zdroje, závažnosti a stavy úkolů), `…SeoTasks.SeoTaskSettingsDisplayDriver`, `…Views.SeoTaskSettings.Edit`,
  `…SeoTasks.Services.SeoTaskReportService` (texty e-mailu), `…SeoTasks.Services.SeoTaskCsvExporter` (záhlaví CSV)
  – SEO úkoly; položka menu v `…AdminMenu`,
- `…Controllers.HistoryController`, `…Views.History.Index` – historie metrik; položka menu v `…AdminMenu`, hláška
  o souhrnu z historie ve `…Views.Admin.Comparison`.

Stejný text použitý ve dvou typech nebo views potřebuje v `.po` dvě položky (jednu pro každý kontext).

## 12. Sestavení a ověření

```powershell
dotnet build PV.GoogleSearchConsoleModule.csproj
```

Modul se spouští v hostitelské aplikaci (kap. 0). Testovací projekty nejsou, změny se ověřují ručně:

1. Ve **Funkcích** zapnout „Google Search Console Dashboard“ (případně i widgety).
2. V **Nastavení → Integrace → Google Search Console** zadat property a klíč, zapnout modul a uložit: musí přijít
   notifikace o funkčním připojení. Ověřit i „Otestovat připojení“ s neuloženými hodnotami.
3. Neplatná property, období nebo JSON: chyba u pole, nic se neuloží a klíč se do formuláře nevrátí.
4. **Nástroje → Analytika → Google Search Console → Přehled**: metriky, graf, tabulky, české názvy zemí a zařízení.
5. Cizí property: hláška o chybějícím přístupu místo nul.
6. Filtr nad přehledem: změna období a typu vyhledávání (obrázky, Discover: bez dotazů, pozice „—“), záložky
   přenáší výběr. **Příležitosti**: tabulky dotazů na dosah a stránek s nízkým CTR, u Discover informační hláška.
   **Čerstvá data**: graf končí včera, neúplné dny přerušovaně. **Značka**: po vyplnění výrazu v nastavení výběr
   dotazů a upozornění nad daty. **Srovnání**: předchozí období a meziročně, karty se změnami, tabulky, varování
   u období staršího než 16 měsíců. **Detail**: proklik z dotazu nebo stránky v tabulkách, souhrn, graf, související
   tabulka s prokliky na opačný detail, změna filtru zůstane na detailu. **Kanibalizace**: dotazy s více stránkami,
   podíly zobrazení, u Discover informační hláška.
7. Zapnout feature „Google Search Console – panel v editoru obsahu“ a otevřít publikovanou stránku s Autoroute:
   u typu se SEO karta v záložce SEO, jinak panel dole; data se načtou až po zobrazení panelu, metriky se změnou proti
   předchozímu období, dotazy, tipy, odkazy v novém okně. Nepublikovaná položka: hláška bez volání API. Domovská stránka:
   adresa `/`.
8. Na Admin Dashboard přidat widget „Google Search Console“ pro každý druh dat a ověřit, že nemá vodorovný posuvník.
9. Zapnout feature „Google Search Console – SEO audit webu“. V nastavení (sekce SEO audit webu) zkontrolovat výchozí
   adresu a limity, v **Nástroje → Analytika → Google Search Console → SEO audit** spustit audit: průběh se obnovuje,
   po skončení je běh v seznamu. Ve výsledcích filtry podle stavu, hledání v adrese, stránkování, přesměrování
   s řetězcem, stránky blokované v robots.txt a stránky jen ze sitemapy. Zastavení běžícího auditu: stav Zastaveno.
   Restart aplikace během auditu: běh se do 15 minut označí jako Přerušeno.
10. Po auditu výsledky: skóre a počty, záložka **Nálezy** (pravidla podle oblastí), proklik na stránky s nálezem
    (podrobnost, související adresa, text titulku/popisu), **Detail** adresy. U staršího běhu tlačítko **Vyhodnotit
    výsledky**. Kontrolní stránky: chybějící titulek, duplicitní popis, H1, obrázek bez `alt`, neplatný JSON-LD, odkaz
    na 404, canonical jinam, `noindex` ve sitemapě.
11. Druhý audit: změny skóre a počtů, sloupec Změna, „Vyřešeno od minulého běhu“. Export CSV (všechny nálezy
    i jedno pravidlo) otevřít v Excelu: sloupce, diakritika. Tlačítko **Upravit** u stránky s Autoroute a u domovské
    stránky otevře editor. Panel v editoru obsahu: sekce SEO audit s nálezy a skóre stránky.
12. Zapnout feature „Google Search Console – indexace“. V nastavení sekce Indexace (limit, interval, automatika).
    **Nástroje → Analytika → Google Search Console → Indexace**: **Synchronizovat stránky** (notifikace s počty,
    seznam publikovaných stránek s Autoroute a domovské stránky), **Zkontrolovat teď** (až 20 stránek, stav
    a stav pokrytí, poslední procházení, odkaz do Search Console, počítadlo kvóty). **Zkontrolovat** u jedné stránky.
    Úprava a publikování stránky: po synchronizaci štítek „změněno“. Cizí property nebo neplatný klíč: červená
    hláška nahoře. Se zapnutou automatikou po 10 minutách přibudou kontroly v rámci limitu.
13. Indexace, detail a důvody: po aktualizaci z verze bez sloupce `CoverageState` **Synchronizovat stránky**,
    pak karta „Důvody podle Googlu“ (počty, mimo index nahoře), klik na důvod filtruje seznam, „Zrušit filtr
    důvodu“. Klik na název stránky → detail (stav, canonical, sitemapy, odkazující stránky, rich results),
    **Zkontrolovat znovu** se vrátí na detail. Stránka s canonicalem na jinou adresu: upozornění v detailu
    i v panelu. Panel v editoru obsahu sledované stránky: sekce „Indexace v Googlu“, detail v novém okně. Detail
    adresy SEO auditu pro stránku s Autoroute: karta „Indexace v Googlu“. Vypnutá feature Indexace: panel i audit
    bez sekce, bez chyby.
14. Záložka **Sitemapy**: **Zkontrolovat sitemapy** (notifikace), seznam ze Search Console (data, počty, chyby),
    sitemapy webu z robots.txt (zapnutý OrchardCore.Sitemaps) s počty adres, porovnání (stránka vynechaná ze sitemapy
    se objeví v „Chybí ve sitemapách“). Bez povolení odesílání nejsou tlačítka Odeslat. Po zaškrtnutí **Povolit
    odesílání sitemap** a s oprávněním Úplné: **Odeslat do Search Console** u neodeslané sitemapy (po odeslání štítek
    „odesláno“), s oprávněním Omezené hláška „Google sitemapu odmítl“.
15. Zapnout feature „Google Search Console – rychlost stránek“. V nastavení sekce Rychlost stránek: API klíč (po uložení
    se nevrací, prázdné pole ho ponechá, „Odebrat uložený klíč“ ho smaže), stránky (neplatný řádek → chyba s číslem
    řádku, víc než 20 → chyba), plán. **Nástroje → Analytika → Google Search Console → Rychlost stránek**: **Změřit
    teď**, průběh se obnovuje, po skončení tabulka se skóre a CWV. **Zastavit** během měření. Detail: záložky Mobil /
    Počítač, laboratoř, CrUX stránky a webu (malý web: „Google nemá dost dat“), příležitosti, historie. Neplatný klíč:
    červená hláška nahoře a běh skončí po prvním měření. Stránka mimo internet (`localhost`): chyba u stránky.
16. Rychlost stránek, vývoj a srovnání: s klíčem a zapnutým Chrome UX Report API po **Změřit teď** v detailu karta
    „Vývoj u skutečných návštěvníků“ se třemi grafy (stránka a web, prahy), u stránky bez dat jen web s upozorněním.
    Bez zapnutého Chrome UX Report API žlutá hláška v přehledu i detailu. Druhé měření hned potom historii CrUX znovu
    nenačítá (3 dny). Graf „Vývoj laboratorních skóre“ od dvou úspěšných měření. Záložka **Srovnání stránek**: přepínač
    Mobil / Počítač, sloupcový graf, tabulka (hvězdička u laboratorních hodnot), společné příležitosti.
17. Rychlost v panelu a widgetu: editor publikované stránky, jejíž adresa je mezi měřenými stránkami (zkusit i adresu
    s `www` nebo lomítkem na konci v nastavení) → sekce „Rychlost stránek“, detail v novém okně; neměřená stránka bez
    sekce. Widget s druhem „Rychlost stránek“: tabulka stránek se skóre a tečkou CWV, funguje i s nenakonfigurovaným
    Search Console. Vypnutá feature PageSpeed: druh v editoru widgetu chybí, uložený widget ukáže hlášku.
18. Zapnout feature „Google Search Console – SEO úkoly“. **Nástroje → Analytika → Google Search Console → SEO úkoly**:
    **Přepočítat teď** (notifikace s počty), skóre se složkami (vypnutá feature: „není zapnutá“), úkoly ze zapnutých
    zdrojů seřazené podle dopadu, počty a filtr, odkaz **Detail** do zdroje. **Vyřešeno** u úkolu, jehož problém trvá:
    po přepočtu znovu otevřený se štítkem „znovu otevřeno“. Oprava problému (např. doplněný popis) + nový audit +
    přepočet: úkol „vyřešeno automaticky“. **Ignorovat**: úkol zmizí z otevřených a přepočet ho nemění. Bez Search
    Console modrá hláška o řazení podle závažnosti. Graf vývoje skóre od druhého dne.
19. SEO úkoly, export a e-mail: **Export CSV** s filtrem (Excel: sloupce, diakritika). Bez funkce Email: žlutá hláška
    v nastavení, tlačítko **Odeslat souhrn e-mailem** chybí. Se zapnutou a nastavenou funkcí Email: v nastavení sekce
    SEO úkoly (neplatná adresa → chyba u pole, zapnutý e-mail bez příjemců → chyba), **Odeslat souhrn e-mailem**
    (notifikace, e-mail se skóre, úkoly, návštěvností a odkazem; čeština podle výchozí kultury webu). Špatný SMTP:
    červená notifikace s chybou a chyba pod tlačítky i v nastavení. Automatické odeslání: den odeslání = dnes, po 7:00
    nejpozději do hodiny.
20. Widget s druhem „SEO skóre a úkoly“: skóre se složkami, počty chyb, varování a upozornění, 5 úkolů (dlouhé názvy
    zkrácené, bez vodorovného posuvníku), tlačítko **SEO úkoly**; před prvním přepočtem hláška „ještě nejsou spočítané“.
    Vypnutá feature SeoTasks: druh v editoru widgetu chybí, uložený widget ukáže hlášku.
21. Zapnout feature „Google Search Console – historie metrik“. **Nástroje → Analytika → Google Search Console →
    Historie**: **Aktualizovat teď** (notifikace s počtem dní, první aktualizace asi 480 dní), uložený rozsah, tabulka
    po letech (hvězdička u neúplného roku), grafy po měsících, tabulka měsíců s meziroční změnou (první rok „—“).
    Druhá aktualizace načte jen posledních ~10 dní. Cizí property: červená hláška „Poslední aktualizace selhala“.
    Změna property v nastavení: prázdná historie a po aktualizaci nová; návrat k původní property ukáže původní historii.
22. Historie, snímky a srovnání: po **Aktualizovat teď** (u existující historie i po aktualizaci modulu) karta „Stránky
    a dotazy po měsících“ se záložkami Stránky / Dotazy, výběr měsíců, tabulka se změnou a štítky „nové“ / „vypadlo“.
    Druhá aktualizace snímky znovu nenačítá. Záložka **Srovnání**: meziročně s obdobím 365 dní – dokud historie
    nepokrývá celé loňské období, žluté varování; s pokrytou historií modrá hláška a loňské souhrny z historie
    (ověřit na webu s historií delší než 16 měsíců, případně ručně vloženými dny). S filtrem značky nebo typem Obrázky
    zůstane varování.
23. Společné záložky: na Přehledu, Příležitostech, Srovnání a Kanibalizaci i na stránkách Historie, SEO audit (včetně
    výsledků, pravidla a detailu adresy), Indexace (Stránky, Sitemapy, detail), Rychlost stránek (Přehled, Srovnání,
    detail) a SEO úkoly je pod nadpisem stejný řádek záložek s aktivní sekcí. Po vypnutí feature její záložka zmizí.
    Filtr období a typu se přenáší mezi prvními čtyřmi záložkami. Bez nakonfigurovaného připojení jsou záložky vidět
    nad hláškou „není nakonfigurováno“.
