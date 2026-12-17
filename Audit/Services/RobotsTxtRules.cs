using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Pravidla <c>robots.txt</c> pro jednoho robota (RFC 9309): skupina podle <c>User-agent</c>, <c>Allow</c>
    /// a <c>Disallow</c> se zástupnými znaky <c>*</c> a <c>$</c>, rozhoduje nejdelší shoda, při shodě délky <c>Allow</c>.
    /// </summary>
    public sealed class RobotsTxtRules
    {
        /// <summary>Největší počet pravidel, která se načtou (ochrana před obřím souborem).</summary>
        private const int MaxRules = 2000;

        private readonly List<Rule> _rules;

        /// <summary>
        /// Vytvoří pravidla.
        /// </summary>
        /// <param name="rules">Pravidla vybrané skupiny.</param>
        /// <param name="sitemaps">Adresy sitemap.</param>
        /// <param name="crawlDelaySeconds">Hodnota <c>Crawl-delay</c>.</param>
        private RobotsTxtRules(List<Rule> rules, IReadOnlyList<string> sitemaps, double? crawlDelaySeconds)
        {
            _rules = rules;
            Sitemaps = sitemaps;
            CrawlDelaySeconds = crawlDelaySeconds;
        }

        /// <summary>Pravidla, která povolují vše (chybějící nebo nedostupný <c>robots.txt</c>).</summary>
        public static RobotsTxtRules AllowAll { get; } = new([], [], null);

        /// <summary>Adresy sitemap uvedené v souboru (<c>Sitemap:</c>), platí pro všechny roboty.</summary>
        public IReadOnlyList<string> Sitemaps { get; }

        /// <summary>Prodleva <c>Crawl-delay</c> vybrané skupiny v sekundách (nestandardní, ale běžná).</summary>
        public double? CrawlDelaySeconds { get; }

        /// <summary>
        /// Načte pravidla ze souboru pro daného robota. Použije skupinu, jejíž <c>User-agent</c> je obsažen v názvu
        /// robota (nejdelší shoda), jinak skupinu <c>*</c>.
        /// </summary>
        /// <param name="content">Obsah <c>robots.txt</c>.</param>
        /// <param name="userAgent">Název robota (produktový token, např. <c>PVSeoAudit</c>).</param>
        /// <returns>Pravidla.</returns>
        public static RobotsTxtRules Parse(string? content, string userAgent)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return AllowAll;
            }

            var groups = new List<Group>();
            var sitemaps = new List<string>();
            Group? current = null;
            var lastWasAgent = false;
            var ruleCount = 0;

            foreach (var rawLine in content.Split('\n'))
            {
                var line = rawLine;
                var comment = line.IndexOf('#');
                if (comment >= 0)
                {
                    line = line[..comment];
                }

                var colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                var key = line[..colon].Trim().ToLowerInvariant();
                var value = line[(colon + 1)..].Trim();

                if (key == "user-agent")
                {
                    // Více řádků User-agent po sobě tvoří jednu skupinu.
                    if (!lastWasAgent || current == null)
                    {
                        current = new Group();
                        groups.Add(current);
                    }

                    current.Agents.Add(value.ToLowerInvariant());
                    lastWasAgent = true;
                    continue;
                }

                lastWasAgent = false;

                switch (key)
                {
                    case "allow":
                    case "disallow":
                        // Prázdné Disallow povoluje vše, prázdné Allow nic nemění.
                        if (current != null && value.Length > 0 && ruleCount < MaxRules)
                        {
                            current.Rules.Add(new Rule(value, key == "allow"));
                            ruleCount++;
                        }

                        break;

                    case "crawl-delay":
                        if (current != null
                            && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var delay)
                            && delay >= 0)
                        {
                            current.CrawlDelay = delay;
                        }

                        break;

                    case "sitemap":
                        if (value.Length > 0)
                        {
                            sitemaps.Add(value);
                        }

                        break;
                }
            }

            var agent = userAgent.ToLowerInvariant();
            var selected = groups
                .SelectMany(g => g.Agents
                    .Where(a => a != "*" && agent.Contains(a, StringComparison.Ordinal))
                    .Select(a => (Group: g, a.Length)))
                .OrderByDescending(x => x.Length)
                .Select(x => x.Group)
                .FirstOrDefault()
                ?? groups.FirstOrDefault(g => g.Agents.Contains("*"));

            return selected != null
                ? new RobotsTxtRules(selected.Rules, sitemaps, selected.CrawlDelay)
                : new RobotsTxtRules([], sitemaps, null);
        }
        /// <summary>
        /// Zjistí, zda robot smí adresu procházet.
        /// </summary>
        /// <param name="pathAndQuery">Cesta a dotaz adresy (<c>/blog?page=2</c>), jak je v URL (zakódovaná).</param>
        /// <returns><c>true</c>, pokud ji žádné pravidlo nezakazuje.</returns>
        public bool IsAllowed(string pathAndQuery)
        {
            if (_rules.Count == 0)
            {
                return true;
            }

            if (string.IsNullOrEmpty(pathAndQuery))
            {
                pathAndQuery = "/";
            }

            Rule? best = null;
            foreach (var rule in _rules)
            {
                if (!rule.IsMatch(pathAndQuery))
                {
                    continue;
                }

                if (best == null
                    || rule.Pattern.Length > best.Pattern.Length
                    || (rule.Pattern.Length == best.Pattern.Length && rule.Allow && !best.Allow))
                {
                    best = rule;
                }
            }

            return best?.Allow ?? true;
        }

        /// <summary>
        /// Skupina pravidel pro jednoho nebo více robotů.
        /// </summary>
        private sealed class Group
        {
            /// <summary>Názvy robotů (malými písmeny).</summary>
            public List<string> Agents { get; } = [];

            /// <summary>Pravidla skupiny.</summary>
            public List<Rule> Rules { get; } = [];

            /// <summary>Prodleva <c>Crawl-delay</c> v sekundách.</summary>
            public double? CrawlDelay { get; set; }
        }

        /// <summary>
        /// Jedno pravidlo <c>Allow</c> nebo <c>Disallow</c>.
        /// </summary>
        private sealed class Rule
        {
            private readonly Regex? _regex;

            /// <summary>
            /// Vytvoří pravidlo.
            /// </summary>
            /// <param name="pattern">Vzor cesty.</param>
            /// <param name="allow">Zda jde o <c>Allow</c>.</param>
            public Rule(string pattern, bool allow)
            {
                Pattern = pattern;
                Allow = allow;

                if (pattern.Contains('*') || pattern.EndsWith('$'))
                {
                    var builder = new StringBuilder("^");
                    var anchored = pattern.EndsWith('$');
                    var body = anchored ? pattern[..^1] : pattern;
                    foreach (var part in body.Split('*'))
                    {
                        if (builder.Length > 1)
                        {
                            builder.Append(".*");
                        }

                        builder.Append(Regex.Escape(part));
                    }

                    if (anchored)
                    {
                        builder.Append('$');
                    }

                    _regex = new Regex(builder.ToString(), RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
                }
            }

            /// <summary>Vzor cesty.</summary>
            public string Pattern { get; }

            /// <summary>Zda jde o <c>Allow</c>.</summary>
            public bool Allow { get; }

            /// <summary>
            /// Zda vzor odpovídá cestě (prefix, případně se zástupnými znaky).
            /// </summary>
            /// <param name="path">Cesta a dotaz.</param>
            /// <returns><c>true</c> při shodě.</returns>
            public bool IsMatch(string path)
            {
                if (_regex == null)
                {
                    return path.StartsWith(Pattern, StringComparison.Ordinal);
                }

                try
                {
                    return _regex.IsMatch(path);
                }
                catch (RegexMatchTimeoutException)
                {
                    return false;
                }
            }
        }
    }
}
