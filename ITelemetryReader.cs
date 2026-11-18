using MongoLib.Documents;

namespace MongoLib
{
    public interface ITelemetryReader
    {
        Task<FlightDocument?> GetFlightAsync(string flightId, CancellationToken ct = default);

        /// <summary>Flights whose start time is within the given range, newest first. Null bounds are open-ended.</summary>
        Task<IReadOnlyList<FlightDocument>> GetFlightsAsync
        (
            DateTime? from = null,
            DateTime? to = null,
            CancellationToken ct = default
        );

        Task<IReadOnlyList<FieldCatalogDocument>> GetFieldCatalogAsync(CancellationToken ct = default);

        /// <summary>Samples of one field in a flight within [from, to], ordered by timestamp.</summary>
        Task<IReadOnlyList<TelemetrySample>> GetSamplesAsync
        (
            string flightId,
            string field,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        );

        Task<IReadOnlyList<TelemetryPacketDocument>> GetPacketsAsync
        (
            string flightId,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        );
    }
}