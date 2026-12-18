using System.Security.Cryptography;
using System.Text;
using Google.Apis.Auth.OAuth2;
using Google.Apis.SearchConsole.v1;
using Google.Apis.Services;
using Microsoft.Extensions.Logging;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Poskytuje klienty Google Search Console API.
    /// </summary>
    public interface IGoogleSearchConsoleClientProvider
    {
        /// <summary>
        /// Vrátí sdíleného klienta pro daný klíč servisního účtu. Klient se znovu vytvoří jen po změně klíče.
        /// Volající ho nesmí uvolnit (<c>Dispose</c>).
        /// </summary>
        /// <param name="serviceAccountKey">JSON klíč servisního účtu.</param>
        /// <returns>Sdílený klient Search Console API.</returns>
        /// <exception cref="GoogleSearchConsoleException">Klíč servisního účtu nejde načíst.</exception>
        Task<SearchConsoleService> GetClientAsync(string serviceAccountKey);

        /// <summary>
        /// Vrátí sdíleného klienta s oprávněním k zápisu (scope <c>webmasters</c>), např. pro odeslání sitemapy.
        /// Drží se odděleně od klienta jen pro čtení, aby běžná volání žádala Google jen o čtení. Volající ho nesmí
        /// uvolnit (<c>Dispose</c>).
        /// </summary>
        /// <param name="serviceAccountKey">JSON klíč servisního účtu.</param>
        /// <returns>Sdílený klient Search Console API s oprávněním k zápisu.</returns>
        /// <exception cref="GoogleSearchConsoleException">Klíč servisního účtu nejde načíst.</exception>
        Task<SearchConsoleService> GetWriteClientAsync(string serviceAccountKey);

        /// <summary>
        /// Vytvoří nového, nesdíleného klienta (např. pro test neuloženého klíče). Volající ho musí uvolnit.
        /// </summary>
        /// <param name="serviceAccountKey">JSON klíč servisního účtu.</param>
        /// <returns>Nový klient Search Console API.</returns>
        /// <exception cref="GoogleSearchConsoleException">Klíč servisního účtu nejde načíst.</exception>
        SearchConsoleService CreateClient(string serviceAccountKey);
    }

    /// <summary>
    /// Implementace <see cref="IGoogleSearchConsoleClientProvider"/>, registrovaná jako singleton tenantu.
    /// </summary>
    /// <remarks>
    /// <see cref="SearchConsoleService"/> je thread-safe a drží vlastní <see cref="HttpClient"/> a OAuth token.
    /// Sdílený klient se proto drží v paměti a nahradí se jen tehdy, když se změní otisk (SHA-256) klíče.
    /// Nahrazený klient se neuvolňuje, protože ho mohou ještě používat běžící requesty; uvolní ho GC.
    /// Aktuální klient se uvolní při ukončení tenantu.
    /// </remarks>
    public sealed class GoogleSearchConsoleClientProvider : IGoogleSearchConsoleClientProvider, IDisposable
    {
        /// <summary>
        /// Název aplikace posílaný v hlavičce User-Agent.
        /// </summary>
        private const string ApplicationName = "PV.GoogleSearchConsoleModule";

        /// <summary>
        /// Klient spolu s otiskem klíče, ze kterého vznikl (neměnný, zapisuje se atomicky jako celek).
        /// </summary>
        /// <param name="Fingerprint">Otisk klíče.</param>
        /// <param name="Client">Klient vytvořený z tohoto klíče.</param>
        private sealed record ClientEntry(string Fingerprint, SearchConsoleService Client);

        private readonly SemaphoreSlim _lock = new(1, 1);
        private readonly ILogger<GoogleSearchConsoleClientProvider> _logger;

        private volatile ClientEntry? _entry;
        private volatile ClientEntry? _writeEntry;

        /// <summary>
        /// Vytvoří instanci poskytovatele.
        /// </summary>
        /// <param name="logger">Logger.</param>
        public GoogleSearchConsoleClientProvider(ILogger<GoogleSearchConsoleClientProvider> logger)
        {
            _logger = logger;
        }

        /// <inheritdoc/>
        public Task<SearchConsoleService> GetClientAsync(string serviceAccountKey)
            => GetSharedClientAsync(serviceAccountKey, write: false);

        /// <inheritdoc/>
        public Task<SearchConsoleService> GetWriteClientAsync(string serviceAccountKey)
            => GetSharedClientAsync(serviceAccountKey, write: true);

        /// <inheritdoc/>
        public SearchConsoleService CreateClient(string serviceAccountKey)
            => CreateClient(serviceAccountKey, write: false);

        /// <summary>
        /// Vrátí sdíleného klienta pro klíč a druh oprávnění; nového vytvoří jen po změně klíče.
        /// </summary>
        /// <param name="serviceAccountKey">JSON klíč servisního účtu.</param>
        /// <param name="write">Klient s oprávněním k zápisu (<c>webmasters</c>), jinak jen pro čtení.</param>
        /// <returns>Sdílený klient.</returns>
        /// <exception cref="GoogleSearchConsoleException">Klíč servisního účtu nejde načíst.</exception>
        private async Task<SearchConsoleService> GetSharedClientAsync(string serviceAccountKey, bool write)
        {
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serviceAccountKey)));

            // Rychlá cesta bez zámku: klient pro stejný klíč už existuje.
            var entry = write ? _writeEntry : _entry;
            if (entry?.Fingerprint == fingerprint)
            {
                return entry.Client;
            }

            await _lock.WaitAsync();
            try
            {
                entry = write ? _writeEntry : _entry;
                if (entry?.Fingerprint == fingerprint)
                {
                    return entry.Client;
                }

                var client = CreateClient(serviceAccountKey, write);
                if (write)
                {
                    _writeEntry = new ClientEntry(fingerprint, client);
                }
                else
                {
                    _entry = new ClientEntry(fingerprint, client);
                }

                _logger.LogDebug("Vytvořen nový klient Google Search Console API (zápis: {Write})", write);
                return client;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Vytvoří nového klienta s požadovaným oprávněním.
        /// </summary>
        /// <param name="serviceAccountKey">JSON klíč servisního účtu.</param>
        /// <param name="write">Scope <c>webmasters</c> (zápis), jinak <c>webmasters.readonly</c>.</param>
        /// <returns>Nový klient; volající ho musí uvolnit, pokud ho nesdílí.</returns>
        /// <exception cref="GoogleSearchConsoleException">Klíč servisního účtu nejde načíst.</exception>
        /// <remarks>
        /// <see cref="CredentialFactory"/> s typem <see cref="ServiceAccountCredential"/> přijme jen klíč servisního účtu.
        /// </remarks>
        private SearchConsoleService CreateClient(string serviceAccountKey, bool write)
        {
            GoogleCredential credential;
            try
            {
                credential = CredentialFactory.FromJson<ServiceAccountCredential>(serviceAccountKey)
                    .ToGoogleCredential()
                    .CreateScoped(write ? SearchConsoleService.Scope.Webmasters : SearchConsoleService.Scope.WebmastersReadonly);
            }
            catch (Exception ex)
            {
                // Zpráva výjimky nesmí obsahovat obsah klíče, proto vlastní text.
                throw new GoogleSearchConsoleException(
                    GoogleSearchConsoleErrorKind.InvalidCredentials, "Klíč servisního účtu nejde načíst.", ex);
            }

            return new SearchConsoleService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = ApplicationName,
            });
        }

        /// <summary>
        /// Uvolní aktuálního sdíleného klienta (při ukončení tenantu).
        /// </summary>
        public void Dispose()
        {
            _entry?.Client.Dispose();
            _entry = null;
            _writeEntry?.Client.Dispose();
            _writeEntry = null;
            _lock.Dispose();
        }
    }
}
