using MongoLib.Documents.Enums;
using ParameterDataLib;
using ParameterDataLib.Enums;

namespace MongoLib
{
    public interface ITelemetryWriter
    {
        Task<bool> TryCreateFlightAsync(long flightId, FlightSource source, FlightValidity validity, DateTime startTime, CancellationToken ct = default);

        Task WritePacketsAsync(long flightId, IEnumerable<ParameterData[]> packets, CancellationToken ct = default);

        Task<long> SetUsedForBaselineAsync(IEnumerable<long> flightIds, CancellationToken ct = default);
    }
}
