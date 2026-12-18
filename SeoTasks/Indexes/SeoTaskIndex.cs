using PV.GoogleSearchConsoleModule.SeoTasks.Models;
using YesSql.Indexes;

namespace PV.GoogleSearchConsoleModule.SeoTasks.Indexes
{
    /// <summary>
    /// Index SEO úkolů: párování při přepočtu, filtry a řazení podle dopadu.
    /// </summary>
    public class SeoTaskIndex : MapIndex
    {
        /// <summary>Klíč problému (<see cref="SeoTask.Key"/>).</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Zdroj (<see cref="SeoTaskSource"/> jako číslo).</summary>
        public int Source { get; set; }

        /// <summary>Kód problému.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Závažnost (<see cref="SeoTaskSeverity"/> jako číslo).</summary>
        public int Severity { get; set; }

        /// <summary>Stav (<see cref="SeoTaskStatus"/> jako číslo).</summary>
        public int Status { get; set; }

        /// <summary>Dopad.</summary>
        public int Impact { get; set; }

        /// <summary>Adresa stránky (zkrácená na <see cref="SeoTaskIndexProvider.MaxUrlLength"/>).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Název stránky (zkrácený na <see cref="SeoTaskIndexProvider.MaxTitleLength"/>), nebo <c>null</c>.</summary>
        public string? PageTitle { get; set; }

        /// <summary>Kdy se problém poprvé objevil (UTC).</summary>
        public DateTime FirstSeenUtc { get; set; }
    }

    /// <summary>
    /// Mapuje <see cref="SeoTask"/> na <see cref="SeoTaskIndex"/>.
    /// </summary>
    public class SeoTaskIndexProvider : IndexProvider<SeoTask>
    {
        /// <summary>Délka klíče (SHA-256 v šestnáctkové soustavě).</summary>
        public const int KeyLength = 64;

        /// <summary>Největší délka kódu.</summary>
        public const int MaxCodeLength = 100;

        /// <summary>Největší délka adresy v indexu.</summary>
        public const int MaxUrlLength = 2048;

        /// <summary>Největší délka názvu stránky v indexu.</summary>
        public const int MaxTitleLength = 500;

        /// <inheritdoc/>
        public override void Describe(DescribeContext<SeoTask> context)
        {
            context.For<SeoTaskIndex>()
                .Map(task => new SeoTaskIndex
                {
                    Key = task.Key,
                    Source = (int)task.Source,
                    Code = Truncate(task.Code, MaxCodeLength)!,
                    Severity = (int)task.Severity,
                    Status = (int)task.Status,
                    Impact = task.Impact,
                    Url = Truncate(task.Url, MaxUrlLength)!,
                    PageTitle = Truncate(task.PageTitle, MaxTitleLength),
                    FirstSeenUtc = task.FirstSeenUtc,
                });
        }

        /// <summary>
        /// Zkrátí text na délku sloupce.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <param name="length">Největší délka.</param>
        /// <returns>Zkrácený text.</returns>
        private static string? Truncate(string? value, int length)
            => value != null && value.Length > length ? value[..length] : value;
    }
}
