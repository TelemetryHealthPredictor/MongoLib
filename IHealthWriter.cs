using MongoLib.Documents;

namespace MongoLib
{
    public interface IHealthWriter
    {
        Task WriteHealthUpdatesAsync(long flightId, IReadOnlyCollection<HealthUpdateEntry> updates, CancellationToken ct = default);

        Task WriteAlertAsync(HealthAlertDocument alert, CancellationToken ct = default);
    }
}
