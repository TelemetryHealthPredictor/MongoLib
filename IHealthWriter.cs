using MongoLib.Documents;

namespace MongoLib
{
    /// <summary>Writes THP's results: health updates in batches, and alerts one at a time.</summary>
    public interface IHealthWriter
    {
        /// <summary>
        /// Writes the updates as one batch document of that flight. Its StartTime and EndTime are the earliest and
        /// latest update timestamps. The caller decides the batch size. Does nothing if <paramref name="updates"/> is empty.
        /// </summary>
        Task WriteHealthUpdatesAsync(long flightId, IReadOnlyCollection<HealthUpdateEntry> updates, CancellationToken ct = default);

        /// <summary>Writes one alert document.</summary>
        Task WriteAlertAsync(HealthAlertDocument alert, CancellationToken ct = default);
    }
}
