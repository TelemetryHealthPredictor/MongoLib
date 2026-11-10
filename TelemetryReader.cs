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

        public async Task<DateTime?> GetLastSampleTimeAsync(string flightId, CancellationToken ct = default)
        {
            FilterDefinitionBuilder<TelemetryBucketDocument> filter = Builders<TelemetryBucketDocument>.Filter;
            ProjectionDefinition<TelemetryBucketDocument> withoutValues =
                Builders<TelemetryBucketDocument>.Projection.Exclude(x => x.Values);

            // The bucket with the highest slab holds the latest sample of the flight
            // (or ties with buckets of other fields in the same slab).
            TelemetryBucketDocument? newest = await _context.TelemetryBuckets
                .Find(filter.Eq(x => x.FlightId, flightId))
                .SortByDescending(x => x.Slab)
                .Project<TelemetryBucketDocument>(withoutValues)
                .FirstOrDefaultAsync(ct);

            if (newest is null)
                return null;

            // All fields' buckets in that slab; the latest sample is the max of their last offsets.
            List<TelemetryBucketDocument> lastSlabBuckets = await _context.TelemetryBuckets
                .Find(filter.And(
                    filter.Eq(x => x.FlightId, flightId),
                    filter.Eq(x => x.Slab, newest.Slab)))
                .Project<TelemetryBucketDocument>(withoutValues)
                .ToListAsync(ct);

            DateTime? latest = null;

            foreach (TelemetryBucketDocument bucket in lastSlabBuckets)
            {
                if (bucket.UsFromBucketStart.Length == 0)
                    continue;

                long micros = SlabMath.SlabStartMicros(bucket.Slab) + bucket.UsFromBucketStart[^1];
                DateTime timestamp = SlabMath.FromMicrosSinceEpoch(micros);

                if (latest is null || timestamp > latest.Value)
                    latest = timestamp;
            }

            return latest;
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