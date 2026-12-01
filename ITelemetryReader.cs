using MongoLib.Documents;

namespace MongoLib
{
    public interface ITelemetryReader
    {
        Task<FlightDocument?> GetFlightAsync(long flightId, CancellationToken ct = default);

        /// <summary>Flights whose start time is within the given range, newest first. Null bounds are open-ended.</summary>
        Task<IReadOnlyList<FlightDocument>> GetFlightsAsync
        (
            DateTime? from = null,
            DateTime? to = null,
            CancellationToken ct = default
        );

        Task<IReadOnlyList<FieldCatalogDocument>> GetFieldCatalogAsync(CancellationToken ct = default);

        /// <summary>Samples of one field in a flight within [from, to), ordered by timestamp.</summary>
        Task<IReadOnlyList<TelemetrySample>> GetSamplesAsync
        (
            long flightId,
            string field,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        );

        /// <summary>Packets of a flight within [from, to), ordered by timestamp.</summary>
        Task<IReadOnlyList<TelemetryPacketDocument>> GetPacketsAsync
        (
            long flightId,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        );
    }
}