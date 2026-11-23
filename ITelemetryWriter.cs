using MongoLib.Documents;
using ParameterDataLib;

namespace MongoLib
{
    public interface ITelemetryWriter
    {
        Task<string?> WritePacketAsync(ParameterData[] measurements, CancellationToken ct = default);

        Task WritePacketsAsync(string flightID, IEnumerable<ParameterData[]> packets, CancellationToken ct = default);
    }
}