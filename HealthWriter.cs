using MongoLib.Documents;

namespace MongoLib
{
    internal sealed class HealthWriter : IHealthWriter
    {
        private readonly MongoContext _context;

        internal HealthWriter(MongoContext context)
        {
            _context = context;
        }

        public async Task WriteHealthUpdatesAsync(long flightId, IReadOnlyCollection<HealthUpdateEntry> updates, CancellationToken ct = default)
        {
            if (updates.Count == 0)
            {
                return;
            }

            HealthUpdateEntry[] entries = updates.ToArray();

            HealthUpdateBatchDocument batch = new HealthUpdateBatchDocument
            {
                FlightId = flightId,
                StartTime = entries.Min(x => x.Timestamp),
                EndTime = entries.Max(x => x.Timestamp),
                Updates = entries
            };

            await _context.HealthUpdates.InsertOneAsync(batch, cancellationToken: ct);
        }

        public async Task WriteAlertAsync(HealthAlertDocument alert, CancellationToken ct = default)
        {
            await _context.HealthAlerts.InsertOneAsync(alert, cancellationToken: ct);
        }
    }
}
