using MongoLib.Documents;
using ParameterDataLib;

namespace MongoLib
{
    public interface ITelemetryWriter
    {
        /// <summary>Creates a new open flight starting at <paramref name="startTime"/>.</summary>
        Task<FlightDocument> CreateFlightAsync(DateTime startTime, CancellationToken ct = default);

        /// <summary>Marks the flight as closed and sets EndTime to the timestamp of the latest packet.</summary>
        Task CloseFlightAsync(string flightId, CancellationToken ct = default);

        /// <summary>
        /// Writes a batch of samples of one field into the flight's slab buckets
        /// and updates the flight's SampleCounts for that field.
        /// </summary>
        Task WritePacketAsync(ParameterData[] measurements, CancellationToken ct = default);
    }
}