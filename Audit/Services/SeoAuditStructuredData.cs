using System.Text.Json;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Výsledek kontroly bloků JSON-LD jedné stránky.
    /// </summary>
    /// <param name="InvalidMessage">Chyba syntaxe prvního neplatného bloku; <c>null</c> = všechny bloky jsou platné.</param>
    /// <param name="MissingRequired">Chybějící povinné vlastnosti ve tvaru <c>Typ.vlastnost</c> (alternativy oddělené „/“).</param>
    /// <param name="MissingRecommended">Chybějící doporučené vlastnosti ve stejném tvaru.</param>
    public sealed record SeoAuditStructuredDataResult(
        string? InvalidMessage,
        IReadOnlyList<string> MissingRequired,
        IReadOnlyList<string> MissingRecommended);

    /// <summary>
    /// Kontrola strukturovaných dat JSON-LD: platná syntaxe a vlastnosti, které Google pro běžné typy vyžaduje nebo
    /// doporučuje (výběr z dokumentace výsledků s rozšířenými informacemi, zjednodušeně). Neověřuje hodnoty ani
    /// typy vlastností; plnou kontrolu dělá Test výsledků s rozšířenými informacemi od Googlu.
    /// </summary>
    public static class SeoAuditStructuredData
    {
        /// <summary>Největší počet hlášených chybějících vlastností jedné stránky (každého druhu).</summary>
        private const int MaxReported = 20;

        /// <summary>
        /// Vlastnosti podle typu: povinné a doporučené. Každá položka je skupina alternativ (stačí jedna z nich).
        /// </summary>
        private static readonly Dictionary<string, (string[][] Required, string[][] Recommended)> _types = new(StringComparer.Ordinal)
        {
            ["Product"] = ([["name"], ["offers", "review", "aggregateRating"]], [["image"], ["description"], ["brand"]]),
            ["Offer"] = ([["price", "priceSpecification"]], [["priceCurrency"], ["availability"]]),
            ["AggregateRating"] = ([["ratingValue"], ["ratingCount", "reviewCount"]], []),
            ["Review"] = ([["author"], ["reviewRating"]], [["datePublished"]]),
            ["Rating"] = ([["ratingValue"]], [["bestRating"]]),
            ["BreadcrumbList"] = ([["itemListElement"]], []),
            ["ListItem"] = ([["position"]], [["name", "item"]]),
            ["FAQPage"] = ([["mainEntity"]], []),
            ["QAPage"] = ([["mainEntity"]], []),
            ["Question"] = ([["name"]], [["acceptedAnswer", "suggestedAnswer"]]),
            ["Answer"] = ([["text"]], []),
            ["HowTo"] = ([["name"], ["step"]], [["image"], ["totalTime"]]),
            ["Event"] = ([["name"], ["startDate"], ["location"]], [["description"], ["image"], ["endDate"], ["offers"]]),
            ["Recipe"] = ([["name"], ["image"]], [["recipeIngredient"], ["recipeInstructions"], ["author"]]),
            ["JobPosting"] = ([["title"], ["description"], ["datePosted"], ["hiringOrganization"]], [["validThrough"], ["employmentType"], ["jobLocation", "applicantLocationRequirements"]]),
            ["VideoObject"] = ([["name"], ["thumbnailUrl"], ["uploadDate"]], [["description"], ["duration"], ["contentUrl", "embedUrl"]]),
            ["Course"] = ([["name"], ["description"]], [["provider"]]),
            ["SoftwareApplication"] = ([["name"]], [["offers"], ["aggregateRating", "review"], ["applicationCategory"], ["operatingSystem"]]),
            ["WebApplication"] = ([["name"]], [["offers"], ["aggregateRating", "review"], ["applicationCategory"], ["operatingSystem"]]),
            ["MobileApplication"] = ([["name"]], [["offers"], ["aggregateRating", "review"], ["applicationCategory"], ["operatingSystem"]]),
            ["LocalBusiness"] = ([["name"], ["address"]], [["telephone"], ["openingHoursSpecification"], ["geo"], ["url"]]),
            ["Organization"] = ([], [["name"], ["url"], ["logo"]]),
            ["Person"] = ([["name"]], []),
            ["WebSite"] = ([], [["name"], ["url"]]),
            ["Article"] = ([], [["headline"], ["image"], ["datePublished"], ["author"]]),
            ["NewsArticle"] = ([], [["headline"], ["image"], ["datePublished"], ["author"]]),
            ["BlogPosting"] = ([], [["headline"], ["image"], ["datePublished"], ["author"]]),
            ["Dataset"] = ([["name"], ["description"]], []),
        };

        /// <summary>
        /// Povinná pravidla typu „aspoň N z vlastností“ (doplněk ke skupinám v <see cref="_types"/>, kde stačí jedna).
        /// Aplikace: Test výsledků s rozšířenými informacemi hlásí jako kritickou chybu, když objekt nemá aspoň dvě
        /// z vlastností <c>offers</c>, <c>aggregateRating</c>, <c>applicationCategory</c> a <c>operatingSystem</c>.
        /// </summary>
        private static readonly Dictionary<string, (int Minimum, string[] Names)[]> _minimumOf = new(StringComparer.Ordinal)
        {
            ["SoftwareApplication"] = [(2, ["offers", "aggregateRating", "applicationCategory", "operatingSystem"])],
            ["WebApplication"] = [(2, ["offers", "aggregateRating", "applicationCategory", "operatingSystem"])],
            ["MobileApplication"] = [(2, ["offers", "aggregateRating", "applicationCategory", "operatingSystem"])],
        };

        /// <summary>
        /// Zkontroluje bloky JSON-LD stránky.
        /// </summary>
        /// <param name="blocks">Obsah bloků <c>script type="application/ld+json"</c>.</param>
        /// <param name="truncatedLength">Délka, na kterou parser bloky zkracuje; bloky této délky se nekontrolují (jsou useknuté).</param>
        /// <returns>Výsledek kontroly.</returns>
        public static SeoAuditStructuredDataResult Check(IEnumerable<string> blocks, int truncatedLength)
        {
            string? invalid = null;
            var required = new List<string>();
            var recommended = new List<string>();

            foreach (var block in blocks)
            {
                if (block.Length >= truncatedLength)
                {
                    continue;
                }

                try
                {
                    using var document = JsonDocument.Parse(block, new JsonDocumentOptions
                    {
                        AllowTrailingCommas = false,
                        CommentHandling = JsonCommentHandling.Disallow,
                        MaxDepth = 64,
                    });
                    Visit(document.RootElement, required, recommended);
                }
                catch (JsonException ex)
                {
                    invalid ??= ex.Message;
                }
            }

            return new SeoAuditStructuredDataResult(
                invalid,
                required.Distinct(StringComparer.Ordinal).Take(MaxReported).ToList(),
                recommended.Distinct(StringComparer.Ordinal).Take(MaxReported).ToList());
        }

        /// <summary>
        /// Projde prvek a všechny vnořené objekty (včetně <c>@graph</c>) a u známých typů zapíše chybějící vlastnosti.
        /// </summary>
        /// <param name="element">Prvek JSON.</param>
        /// <param name="required">Chybějící povinné vlastnosti.</param>
        /// <param name="recommended">Chybějící doporučené vlastnosti.</param>
        private static void Visit(JsonElement element, List<string> required, List<string> recommended)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        Visit(item, required, recommended);
                    }

                    break;

                case JsonValueKind.Object:
                    foreach (var type in GetTypes(element))
                    {
                        if (_types.TryGetValue(type, out var rules))
                        {
                            AddMissing(element, type, rules.Required, required);
                            AddMissing(element, type, rules.Recommended, recommended);
                        }

                        if (_minimumOf.TryGetValue(type, out var minimumRules))
                        {
                            AddMissingMinimum(element, type, minimumRules, required);
                        }
                    }

                    foreach (var property in element.EnumerateObject())
                    {
                        if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                        {
                            Visit(property.Value, required, recommended);
                        }
                    }

                    break;
            }
        }

        /// <summary>
        /// Zapíše skupiny vlastností, ze kterých objekt nemá ani jednu.
        /// </summary>
        /// <param name="element">Objekt.</param>
        /// <param name="type">Typ objektu.</param>
        /// <param name="groups">Skupiny alternativ.</param>
        /// <param name="missing">Seznam chybějících vlastností.</param>
        private static void AddMissing(JsonElement element, string type, string[][] groups, List<string> missing)
        {
            foreach (var group in groups)
            {
                if (!group.Any(name => HasValue(element, name)))
                {
                    missing.Add(type + "." + string.Join(" / ", group));
                }
            }
        }

        /// <summary>
        /// Zapíše pravidla „aspoň N z vlastností“, která objekt nesplňuje, ve tvaru
        /// <c>Typ.(a / b / c) ≥ N</c>.
        /// </summary>
        /// <param name="element">Objekt.</param>
        /// <param name="type">Typ objektu.</param>
        /// <param name="rules">Pravidla: nejmenší počet a vlastnosti, ze kterých se počítá.</param>
        /// <param name="missing">Seznam chybějících vlastností.</param>
        private static void AddMissingMinimum(JsonElement element, string type, (int Minimum, string[] Names)[] rules, List<string> missing)
        {
            foreach (var (minimum, names) in rules)
            {
                if (names.Count(name => HasValue(element, name)) < minimum)
                {
                    missing.Add($"{type}.({string.Join(" / ", names)}) ≥ {minimum}");
                }
            }
        }

        /// <summary>
        /// Zjistí, zda objekt má neprázdnou vlastnost.
        /// </summary>
        /// <param name="element">Objekt.</param>
        /// <param name="name">Název vlastnosti.</param>
        /// <returns><c>true</c>, když vlastnost existuje a není <c>null</c>, prázdný text ani prázdné pole.</returns>
        private static bool HasValue(JsonElement element, string name)
        {
            if (!element.TryGetProperty(name, out var value))
            {
                return false;
            }

            return value.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => false,
                JsonValueKind.String => !string.IsNullOrWhiteSpace(value.GetString()),
                JsonValueKind.Array => value.GetArrayLength() > 0,
                _ => true,
            };
        }

        /// <summary>
        /// Vrátí typy objektu z <c>@type</c> (text nebo pole) bez předpony slovníku (<c>schema:</c>, <c>https://schema.org/</c>).
        /// </summary>
        /// <param name="element">Objekt.</param>
        /// <returns>Názvy typů.</returns>
        private static IEnumerable<string> GetTypes(JsonElement element)
        {
            if (!element.TryGetProperty("@type", out var type))
            {
                yield break;
            }

            if (type.ValueKind == JsonValueKind.String)
            {
                yield return StripPrefix(type.GetString());
            }
            else if (type.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in type.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        yield return StripPrefix(item.GetString());
                    }
                }
            }
        }

        /// <summary>
        /// Odebere z názvu typu předponu slovníku.
        /// </summary>
        /// <param name="value">Název typu.</param>
        /// <returns>Název bez předpony.</returns>
        private static string StripPrefix(string? value)
        {
            value ??= string.Empty;
            var index = Math.Max(value.LastIndexOf('/'), value.LastIndexOf(':'));
            return index >= 0 ? value[(index + 1)..] : value;
        }
    }
}
