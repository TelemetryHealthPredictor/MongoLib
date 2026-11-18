using MongoLib.Documents;
using ParameterDataLib;

namespace MongoLib
{
    public interface ITelemetryWriter
    {
        Task WritePacketAsync(ParameterData[] measurements, CancellationToken ct = default);
    }
}