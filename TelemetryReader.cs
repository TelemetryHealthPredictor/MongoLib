using MongoDB.Driver;
using MongoLib.Documents;
using ParameterDataLib.Enums;

namespace MongoLib
{
    internal sealed class TelemetryReader : ITelemetryReader
    {
        private readonly MongoContext _context;

        internal TelemetryReader(MongoContext context)
        {
            _context = context;
        }

        public async Task<FlightDocument?> GetFlightAsync(long flightId, CancellationToken ct = default)
        {
            return await _context.Flights
                .Find(x => x.FlightId == flightId)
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

        public async Task<IReadOnlyList<FlightDocument>> GetFlightsAsync(
            FlightValidity validity,
            bool? usedForBaseline,
            CancellationToken ct = default)
        {
            FilterDefinitionBuilder<FlightDocument> filter = Builders<FlightDocument>.Filter;
            FilterDefinition<FlightDocument> combined = filter.Eq(x => x.Validity, validity);

            if (usedForBaseline is bool used)
                combined &= filter.Eq(x => x.UsedForBaseline, used);

            return await _context.Flights
                .Find(combined)
                .SortBy(x => x.StartTime)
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
            long flightId,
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

            FilterDefinitionBuilder<TelemetryPacketDocument> filter = Builders<TelemetryPacketDocument>.Filter;
            FilterDefinition<TelemetryPacketDocument> combined = filter.And(
                filter.Eq(x => x.FlightId, flightId),
                filter.AnyEq(x => x.Fields, field),
                filter.Gte(x => x.Timestamp, from),
                filter.Lt(x => x.Timestamp, to)
            );

            List<TelemetryPacketDocument> packets = await _context.TelemetryPackets
                .Find(combined)
                .SortBy(x => x.Timestamp)
                .ToListAsync(ct);

            List<TelemetrySample> samples = new List<TelemetrySample>(packets.Count);

            foreach (TelemetryPacketDocument packet in packets)
            {
                int index = Array.IndexOf(packet.Fields, field);
                if (index >= 0 && index < packet.Values.Length)
                {
                    DateTime timestamp = packet.Timestamp;
                    samples.Add(new TelemetrySample(timestamp, packet.Values[index]));
                }
            }

            return samples;
        }

        public async Task<IReadOnlyList<TelemetryPacketDocument>> GetPacketsAsync
        (
            long flightId,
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

            FilterDefinitionBuilder<TelemetryPacketDocument> filter = Builders<TelemetryPacketDocument>.Filter;
            FilterDefinition<TelemetryPacketDocument> combined = filter.And(
                filter.Eq(x => x.FlightId, flightId),
                filter.Gte(x => x.Timestamp, from),
                filter.Lt(x => x.Timestamp, to)
            );

            return await _context.TelemetryPackets
                .Find(combined)
                .SortBy(x => x.Timestamp)
                .ToListAsync(ct);
        }

        public async Task<DateTime?> GetLatestPacketTimestampAsync(long flightId, CancellationToken ct = default)
        {
            TelemetryPacketDocument? newest = await _context.TelemetryPackets
                .Find(x => x.FlightId == flightId)
                .SortByDescending(x => x.Timestamp)
                .Limit(1)
                .FirstOrDefaultAsync(ct);

            return newest?.Timestamp;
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