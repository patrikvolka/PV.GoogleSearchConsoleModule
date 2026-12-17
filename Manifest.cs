using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Google Search Console Dashboard",
    Id = "PV.GoogleSearchConsoleModule",
    Author = "Patrik Volka",
    Website = "https://patrik-volka.cz",
    Version = "3.0.1",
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
    Description = "Widget „Google Search Console“ pro úvodní stránku administrace (Admin Dashboard): přehled výkonu, nejčastější dotazy, nejlepší stránky, země a zařízení.",
    Dependencies = new[] { "PV.GoogleSearchConsoleModule", "OrchardCore.AdminDashboard", "OrchardCore.Contents" },
    Category = "SEO"
)]
