using MongoLib.Documents;

namespace MongoLib
{
    public interface ITelemetryWriter
    {
        /// <summary>Creates a new open flight starting at <paramref name="startTime"/>.</summary>
        Task<FlightDocument> CreateFlightAsync(DateTime startTime, CancellationToken ct = default);

        /// <summary>Sets EndTime and marks the flight as closed.</summary>
        Task CloseFlightAsync(string flightId, DateTime endTime, CancellationToken ct = default);

        /// <summary>
        /// Writes a batch of samples of one field into the flight's slab buckets
        /// and updates the flight's SampleCounts for that field.
        /// </summary>
        Task WriteSamplesAsync(
            string flightId,
            string field,
            IReadOnlyList<TelemetrySample> samples,
            CancellationToken ct = default);
    }
}