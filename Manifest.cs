using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Google Search Console Dashboard",
    Id = "PV.GoogleSearchConsoleModule",
    Author = "Patrik Volka",
    Website = "https://patrik-volka.cz",
    Version = "3.0.2",
    Description = "Modul pro zobrazování Google Search Console dat v administraci OrchardCore pomocí Google Search Console API.",
    Category = "SEO"
)]

// Hlavní feature musí být deklarovaná výslovně: jakmile má modul nějaký [assembly: Feature], OrchardCore už z [Module]
// samostatnou feature nevytvoří. Typy bez atributu [Feature] (Startup, controller, menu) patří do feature s Id modulu.
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule",
    Name = "Google Search Console Dashboard",
    Description = "Modul pro zobrazování Google Search Console dat v administraci OrchardCore pomocí Google Search Console API.",
    Dependencies = new[] { "OrchardCore.Admin", "OrchardCore.Settings", "OrchardCore.Resources" },
    Category = "SEO"
)]

// Widgety pro Admin Dashboard OrchardCore jako samostatná feature, aby hlavní modul nevyžadoval OrchardCore.AdminDashboard.
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.DashboardWidgets",
    Name = "Google Search Console – widgety dashboardu",
    Description = "Widget „Google Search Console“ pro úvodní stránku administrace (Admin Dashboard): přehled výkonu, nejčastější dotazy, nejlepší stránky, země a zařízení, s funkcí Rychlost stránek i rychlost měřených stránek a s funkcí SEO úkoly SEO skóre a otevřené úkoly.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule", "OrchardCore.AdminDashboard", "OrchardCore.Contents" },
    Category = "SEO"
)]

// Panel v editoru obsahu jako samostatná feature: data Search Console pro publikovanou adresu položky s Autoroute.
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.ContentPanel",
    Name = "Google Search Console – panel v editoru obsahu",
    Description = "Panel s kliknutími, zobrazeními, pozicí a nejčastějšími dotazy stránky přímo v editoru obsahu (typy s Autoroute).",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule", "OrchardCore.Contents" },
    Category = "SEO"
)]

// SEO audit webu: procházení vlastního webu a kontrola stránek, nezávislé na Google API.
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.Audit",
    Name = "Google Search Console – SEO audit webu",
    Description = "Prochází vlastní web jako vyhledávací robot (robots.txt, sitemapa, odkazy) a ukládá stav a SEO údaje stránek.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule" },
    Category = "SEO"
)]

// Indexace: průběžná kontrola publikovaných stránek přes URL Inspection API (stav v indexu Google).
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.Indexing",
    Name = "Google Search Console – indexace",
    Description = "Průběžně kontroluje přes URL Inspection API, zda jsou publikované stránky webu v indexu Google, hlídá denní kvótu API a porovnává sitemapy webu se Search Console.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule", "OrchardCore.Contents", "OrchardCore.Autoroute" },
    Category = "SEO"
)]

// Rychlost stránek: Core Web Vitals a skóre Lighthouse přes PageSpeed Insights API (laboratoř i skuteční návštěvníci).
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.PageSpeed",
    Name = "Google Search Console – rychlost stránek",
    Description = "Měří vybrané stránky přes PageSpeed Insights API: Core Web Vitals skutečných návštěvníků, skóre Lighthouse (výkon, přístupnost, osvědčené postupy, SEO) a příležitosti ke zrychlení, s historií, vývojem za 25 týdnů (CrUX History API), srovnáním stránek a pravidelným měřením.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule" },
    Category = "SEO"
)]

// SEO úkoly: problémy ze SEO auditu, indexace a rychlosti seřazené podle dopadu a souhrnné SEO skóre.
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.SeoTasks",
    Name = "Google Search Console – SEO úkoly",
    Description = "Sloučí problémy ze SEO auditu, indexace a rychlosti stránek do úkolů seřazených podle dopadu (závažnost × návštěvnost stránky), sleduje jejich vyřešení, počítá souhrnné SEO skóre, posílá týdenní souhrn e-mailem (vyžaduje OrchardCore Email) a exportuje úkoly do CSV.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule" },
    Category = "SEO"
)]

// Historie metrik: denní souhrnné metriky webu uložené natrvalo (déle než 16 měsíců Search Console).
[assembly: Feature(
    Id = "PV.GoogleSearchConsoleModule.History",
    Name = "Google Search Console – historie metrik",
    Description = "Ukládá denní souhrnné metriky webu a měsíční snímky nejlepších stránek a dotazů natrvalo (Search Console je uchovává jen 16 měsíců), ukazuje vývoj po měsících a letech s meziročním srovnáním a doplňuje srovnání období staršího než 16 měsíců.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule" },
    Category = "SEO"
)]
