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

        /// <summary>
        /// Vytvoří instanci poskytovatele.
        /// </summary>
        /// <param name="logger">Logger.</param>
        public GoogleSearchConsoleClientProvider(ILogger<GoogleSearchConsoleClientProvider> logger)
        {
            _logger = logger;
        }

        /// <inheritdoc/>
        public async Task<SearchConsoleService> GetClientAsync(string serviceAccountKey)
        {
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serviceAccountKey)));

            // Rychlá cesta bez zámku: klient pro stejný klíč už existuje.
            var entry = _entry;
            if (entry?.Fingerprint == fingerprint)
            {
                return entry.Client;
            }

            await _lock.WaitAsync();
            try
            {
                entry = _entry;
                if (entry?.Fingerprint == fingerprint)
                {
                    return entry.Client;
                }

                var client = CreateClient(serviceAccountKey);
                _entry = new ClientEntry(fingerprint, client);

                _logger.LogDebug("Vytvořen nový klient Google Search Console API");
                return client;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <inheritdoc/>
        /// <remarks>
        /// <see cref="CredentialFactory"/> s typem <see cref="ServiceAccountCredential"/> přijme jen klíč servisního účtu.
        /// </remarks>
        public SearchConsoleService CreateClient(string serviceAccountKey)
        {
            GoogleCredential credential;
            try
            {
                credential = CredentialFactory.FromJson<ServiceAccountCredential>(serviceAccountKey)
                    .ToGoogleCredential()
                    .CreateScoped(SearchConsoleService.Scope.WebmastersReadonly);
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
            _lock.Dispose();
        }
    }
}
