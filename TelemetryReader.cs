using MongoDB.Driver;
using MongoLib.Documents;

namespace MongoLib
{
    internal sealed class TelemetryReader : ITelemetryReader
    {
        private readonly MongoContext _context;

        internal TelemetryReader(MongoContext context)
        {
            _context = context;
        }

        public async Task<FlightDocument?> GetOpenFlightAsync(CancellationToken ct = default)
        {
            return await _context.Flights
                .Find(x => x.Status == FlightStatus.Open)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<FlightDocument?> GetFlightAsync(string flightId, CancellationToken ct = default)
        {
            return await _context.Flights
                .Find(x => x.Id == flightId)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<IReadOnlyList<FlightDocument>> GetFlightsAsync(
            DateTime? from = null,
            DateTime? to = null,
            CancellationToken ct = default)
        {
            FilterDefinitionBuilder<FlightDocument> filter = Builders<FlightDocument>.Filter;
            FilterDefinition<FlightDocument> combined = filter.Empty;

            if (from.HasValue)
                combined &= filter.Gte(x => x.StartTime, from.Value);
            if (to.HasValue)
                combined &= filter.Lte(x => x.StartTime, to.Value);

            return await _context.Flights
                .Find(combined)
                .SortByDescending(x => x.StartTime)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<FieldCatalogDocument>> GetFieldCatalogAsync(CancellationToken ct = default)
        {
            return await _context.FieldCatalog
                .Find(Builders<FieldCatalogDocument>.Filter.Empty)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<TelemetrySample>> GetSamplesAsync
        (
            string flightId,
            string field,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        )
        {
            DateTime fromUtc = ToUtc(from);
            DateTime toUtc = ToUtc(to);

            if (toUtc < fromUtc || toUtc < DateTime.UnixEpoch)
            {
                return [];
            }

            ulong fromMs = fromUtc < DateTime.UnixEpoch ? 0UL : (ulong)new DateTimeOffset(fromUtc).ToUnixTimeMilliseconds();
            ulong toMs = (ulong)new DateTimeOffset(toUtc).ToUnixTimeMilliseconds();

            FilterDefinitionBuilder<TelemetryPacketDocument> filter = Builders<TelemetryPacketDocument>.Filter;
            FilterDefinition<TelemetryPacketDocument> combined = filter.And(
                filter.Eq(x => x.FlightId, flightId),
                filter.AnyEq(x => x.Fields, field),
                filter.Gte(x => x.TimestampMS, fromMs),
                filter.Lte(x => x.TimestampMS, toMs)
            );

            List<TelemetryPacketDocument> packets = await _context.TelemetryPackets
                .Find(combined)
                .SortBy(x => x.TimestampMS)
                .ToListAsync(ct);

            List<TelemetrySample> samples = new List<TelemetrySample>(packets.Count);

            foreach (TelemetryPacketDocument packet in packets)
            {
                int index = Array.IndexOf(packet.Fields, field);
                if (index >= 0 && index < packet.Values.Length)
                {
                    DateTime timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)packet.TimestampMS).UtcDateTime;
                    samples.Add(new TelemetrySample(timestamp, packet.Values[index]));
                }
            }

            return samples;
        }

        public async Task<IReadOnlyList<TelemetryPacketDocument>> GetPacketsAsync
        (
            string flightId,
            DateTime from,
            DateTime to,
            CancellationToken ct = default
        )
        {
            DateTime fromUtc = ToUtc(from);
            DateTime toUtc = ToUtc(to);

            if (toUtc < fromUtc || toUtc < DateTime.UnixEpoch)
            {
                return [];
            }

            ulong fromMs = fromUtc < DateTime.UnixEpoch ? 0UL : (ulong)new DateTimeOffset(fromUtc).ToUnixTimeMilliseconds();
            ulong toMs = (ulong)new DateTimeOffset(toUtc).ToUnixTimeMilliseconds();

            FilterDefinitionBuilder<TelemetryPacketDocument> filter = Builders<TelemetryPacketDocument>.Filter;
            FilterDefinition<TelemetryPacketDocument> combined = filter.And(
                filter.Eq(x => x.FlightId, flightId),
                filter.Gte(x => x.TimestampMS, fromMs),
                filter.Lte(x => x.TimestampMS, toMs)
            );

            return await _context.TelemetryPackets
                .Find(combined)
                .SortBy(x => x.TimestampMS)
                .ToListAsync(ct);
        }

        private static DateTime ToUtc(DateTime dateTime)
        {
            return dateTime.Kind switch
            {
                DateTimeKind.Utc => dateTime,
                DateTimeKind.Local => dateTime.ToUniversalTime(),
                _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
            };
        }
    }
}