using MongoDB.Driver;
using MongoLib.Documents;
using MongoLib.Helpers;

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

        public async Task<IReadOnlyList<TelemetrySample>> GetSamplesAsync(
            string flightId,
            string field,
            DateTime from,
            DateTime to,
            CancellationToken ct = default)
        {
            List<TelemetrySample> result = [];

            long fromMicros = SlabMath.MicrosSinceEpoch(from);
            long toMicros = SlabMath.MicrosSinceEpoch(to);
            if (toMicros < fromMicros)
                return result;

            int fromSlab = SlabMath.SlabOf(Math.Max(fromMicros, 0));
            int toSlab = SlabMath.SlabOf(Math.Max(toMicros, 0));

            FilterDefinitionBuilder<TelemetryBucketDocument> filter = Builders<TelemetryBucketDocument>.Filter;
            FilterDefinition<TelemetryBucketDocument> combined = filter.And(
                filter.Eq(x => x.FlightId, flightId),
                filter.Eq(x => x.Field, field),
                filter.Gte(x => x.Slab, fromSlab),
                filter.Lte(x => x.Slab, toSlab));

            using IAsyncCursor<TelemetryBucketDocument> cursor = await _context.TelemetryBuckets
                .Find(combined)
                .SortBy(x => x.Slab)
                .ToCursorAsync(ct);

            while (await cursor.MoveNextAsync(ct))
            {
                foreach (TelemetryBucketDocument bucket in cursor.Current)
                {
                    long slabStartMicros = SlabMath.SlabStartMicros(bucket.Slab);

                    for (int i = 0; i < bucket.Values.Length; i++)
                    {
                        long micros = slabStartMicros + bucket.UsFromBucketStart[i];
                        if (micros < fromMicros || micros > toMicros)
                            continue;

                        result.Add(new TelemetrySample(SlabMath.FromMicrosSinceEpoch(micros), bucket.Values[i]));
                    }
                }
            }

            return result;
        }
    }
}