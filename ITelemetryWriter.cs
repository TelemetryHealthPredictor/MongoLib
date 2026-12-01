using MongoLib.Documents;
using ParameterDataLib;

namespace MongoLib
{
    public interface ITelemetryWriter
    {
        /// <summary>
        /// Creates the flight document for a flight ID seen for the first time.
        /// </summary>
        /// <returns>True if the flight was created; false if that flight ID is already stored (skip it).</returns>
        Task<bool> TryCreateFlightAsync(long flightId, FlightSource source, bool isNormal, DateTime startTime, CancellationToken ct = default);

        /// <summary>
        /// Writes packets of an existing flight and moves its EndTime forward to the newest one.
        /// </summary>
        Task WritePacketsAsync(long flightId, IEnumerable<ParameterData[]> packets, CancellationToken ct = default);
    }
}
