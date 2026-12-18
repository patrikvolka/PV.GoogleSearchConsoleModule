using PV.GoogleSearchConsoleModule.PageSpeed.Models;
using YesSql.Indexes;

namespace PV.GoogleSearchConsoleModule.PageSpeed.Indexes
{
    /// <summary>
    /// Index měření rychlosti: poslední měření stránky, historie a mazání starých výsledků.
    /// </summary>
    public class PageSpeedMeasurementIndex : MapIndex
    {
        /// <summary>Měřená adresa (zkrácená na <see cref="PageSpeedMeasurementIndexProvider.MaxUrlLength"/>).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Zařízení (<see cref="PageSpeedStrategy"/> jako číslo).</summary>
        public int Strategy { get; set; }

        /// <summary>Kdy měření proběhlo (UTC).</summary>
        public DateTime MeasuredUtc { get; set; }

        /// <summary>Skóre výkonu 0–100; −1 = bez skóre (chyba).</summary>
        public int PerformanceScore { get; set; }

        /// <summary>Zda měření selhalo.</summary>
        public bool HasError { get; set; }
    }

    /// <summary>
    /// Mapuje <see cref="PageSpeedMeasurement"/> na <see cref="PageSpeedMeasurementIndex"/>.
    /// </summary>
    public class PageSpeedMeasurementIndexProvider : IndexProvider<PageSpeedMeasurement>
    {
        /// <summary>Největší délka adresy v indexu (delší se zkrátí, dokument ji má celou).</summary>
        public const int MaxUrlLength = 2048;

        /// <inheritdoc/>
        public override void Describe(DescribeContext<PageSpeedMeasurement> context)
        {
            context.For<PageSpeedMeasurementIndex>()
                .Map(measurement => new PageSpeedMeasurementIndex
                {
                    Url = measurement.Url.Length > MaxUrlLength ? measurement.Url[..MaxUrlLength] : measurement.Url,
                    Strategy = (int)measurement.Strategy,
                    MeasuredUtc = measurement.MeasuredUtc,
                    PerformanceScore = measurement.PerformanceScore ?? -1,
                    HasError = measurement.Error != null,
                });
        }
    }
}
