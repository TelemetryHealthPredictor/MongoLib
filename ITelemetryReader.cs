using MongoLib.Documents;
using ParameterDataLib.Enums;

namespace MongoLib
{
    public interface ITelemetryReader
    {
        Task<FlightDocument?> GetFlightAsync(long flightId, CancellationToken ct = default);

        Task<IReadOnlyList<FlightDocument>> GetFlightsAsync
        (
            DateTime? from = null,
            DateTime? to = null,
            CancellationToken ct = default
        );

        Task<IReadOnlyList<FlightDocument>> GetFlightsAsync
        (
            FlightValidity validity,
            bool? usedForBaseline,
            CancellationToken ct = default
        );

        Task<IReadOnlyList<FieldCatalogDocument>> GetFieldCatalogAsync(CancellationToken ct = default);

        Task<IReadOnlyList<TelemetrySample>> GetSamplesAsync
        (
            long flightId,
            string field,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        );

        Task<DateTime?> GetLatestPacketTimestampAsync(long flightId, CancellationToken ct = default);

        Task<IReadOnlyList<TelemetryPacketDocument>> GetPacketsAsync
        (
            long flightId,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        );
    }
}