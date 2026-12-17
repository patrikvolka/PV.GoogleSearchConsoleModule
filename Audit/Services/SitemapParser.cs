using System.Xml;
using System.Xml.Linq;

namespace PV.GoogleSearchConsoleModule.Audit.Services
{
    /// <summary>
    /// Výsledek načtení jedné sitemapy.
    /// </summary>
    /// <param name="IsIndex">Zda jde o index sitemap (<c>sitemapindex</c>), jehož adresy jsou další sitemapy.</param>
    /// <param name="Locations">Adresy z elementů <c>loc</c>.</param>
    public sealed record SitemapContent(bool IsIndex, IReadOnlyList<string> Locations);

    /// <summary>
    /// Čtení XML sitemapy (protokol sitemaps.org): <c>urlset</c> i <c>sitemapindex</c>, bez DTD.
    /// </summary>
    public static class SitemapParser
    {
        /// <summary>
        /// Načte adresy ze sitemapy.
        /// </summary>
        /// <param name="stream">Obsah sitemapy.</param>
        /// <param name="maxLocations">Nejvyšší počet vrácených adres.</param>
        /// <returns>Obsah sitemapy; neplatné XML vrátí prázdný seznam.</returns>
        public static SitemapContent Parse(Stream stream, int maxLocations)
        {
            ArgumentNullException.ThrowIfNull(stream);

            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true,
            };

            try
            {
                using var reader = XmlReader.Create(stream, settings);
                var document = XDocument.Load(reader);
                var root = document.Root;
                if (root == null)
                {
                    return new SitemapContent(false, []);
                }

                var isIndex = root.Name.LocalName.Equals("sitemapindex", StringComparison.OrdinalIgnoreCase);
                var locations = root.Elements()
                    .SelectMany(e => e.Elements().Where(c => c.Name.LocalName == "loc"))
                    .Select(e => e.Value.Trim())
                    .Where(v => v.Length > 0)
                    .Distinct(StringComparer.Ordinal)
                    .Take(maxLocations)
                    .ToList();

                return new SitemapContent(isIndex, locations);
            }
            catch (XmlException)
            {
                return new SitemapContent(false, []);
            }
        }
    }
}
