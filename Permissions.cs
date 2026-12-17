using OrchardCore.Security.Permissions;

namespace PV.GoogleSearchConsoleModule
{
    /// <summary>
    /// Oprávnění modulu. Ve výchozím stavu je má jen role Administrator.
    /// </summary>
    public class Permissions : IPermissionProvider
    {
        /// <summary>
        /// Správa nastavení modulu (property, klíč servisního účtu, období) a test připojení.
        /// </summary>
        public static readonly Permission ManageGoogleSearchConsole = new("ManageGoogleSearchConsole", "Spravovat Google Search Console");

        /// <summary>
        /// Zobrazení dashboardu a widgetů s daty z Google Search Console. Implikuje ho <see cref="ManageGoogleSearchConsole"/>:
        /// kdo smí nastavení spravovat, smí vidět i data (jinak by tlačítko „Zobrazit přehled“ v nastavení vedlo na 403).
        /// </summary>
        public static readonly Permission ViewGoogleSearchConsole = new("ViewGoogleSearchConsole", "Zobrazit Google Search Console", [ManageGoogleSearchConsole]);

        /// <summary>
        /// Všechna oprávnění modulu.
        /// </summary>
        private readonly IEnumerable<Permission> _allPermissions =
        [
            ManageGoogleSearchConsole,
            ViewGoogleSearchConsole,
        ];

        /// <inheritdoc/>
        public Task<IEnumerable<Permission>> GetPermissionsAsync()
           => Task.FromResult(_allPermissions);

        /// <inheritdoc/>
        public IEnumerable<PermissionStereotype> GetDefaultStereotypes() =>
        [
            new PermissionStereotype
            {
                Name = "Administrator",
                Permissions = _allPermissions,
            },
        ];
    }
}
