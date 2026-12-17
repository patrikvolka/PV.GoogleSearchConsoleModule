using System.Text.Json;

namespace PV.GoogleSearchConsoleModule.Services
{
    /// <summary>
    /// Výsledek kontroly JSON klíče servisního účtu.
    /// </summary>
    public enum ServiceAccountKeyStatus
    {
        /// <summary>Klíč je platný JSON servisního účtu.</summary>
        Valid,

        /// <summary>Text není platný JSON objekt.</summary>
        InvalidJson,

        /// <summary>JSON není klíč servisního účtu (chybí <c>type: service_account</c>).</summary>
        NotServiceAccount,

        /// <summary>Chybí <c>client_email</c> nebo <c>private_key</c>.</summary>
        MissingFields,
    }

    /// <summary>
    /// Kontroluje a čte JSON klíč servisního účtu Google bez vytváření credentialu.
    /// </summary>
    /// <remarks>Obsah klíče se nikdy neloguje.</remarks>
    public static class ServiceAccountKeyParser
    {
        /// <summary>
        /// Zkontroluje JSON klíče a vrátí e-mail servisního účtu.
        /// </summary>
        /// <param name="json">Obsah JSON souboru s klíčem.</param>
        /// <param name="clientEmail">E-mail servisního účtu (<c>client_email</c>), pokud je klíč platný; jinak <c>null</c>.</param>
        /// <returns>Výsledek kontroly.</returns>
        public static ServiceAccountKeyStatus Parse(string? json, out string? clientEmail)
        {
            clientEmail = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                return ServiceAccountKeyStatus.InvalidJson;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    return ServiceAccountKeyStatus.InvalidJson;
                }

                if (!root.TryGetProperty("type", out var type)
                    || type.ValueKind != JsonValueKind.String
                    || type.GetString() != "service_account")
                {
                    return ServiceAccountKeyStatus.NotServiceAccount;
                }

                var email = GetString(root, "client_email");
                var privateKey = GetString(root, "private_key");

                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(privateKey))
                {
                    return ServiceAccountKeyStatus.MissingFields;
                }

                clientEmail = email;
                return ServiceAccountKeyStatus.Valid;
            }
            catch (JsonException)
            {
                return ServiceAccountKeyStatus.InvalidJson;
            }
        }

        /// <summary>
        /// Vrátí řetězcovou hodnotu vlastnosti JSON objektu.
        /// </summary>
        /// <param name="element">JSON objekt.</param>
        /// <param name="name">Název vlastnosti.</param>
        /// <returns>Hodnota vlastnosti, nebo <c>null</c>, pokud chybí nebo není řetězec.</returns>
        private static string? GetString(JsonElement element, string name)
            => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }
}
