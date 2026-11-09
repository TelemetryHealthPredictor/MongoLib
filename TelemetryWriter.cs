using MongoDB.Bson;
using MongoDB.Driver;
using MongoLib.Documents;
using MongoLib.Helpers;

namespace MongoLib
{
    internal sealed class TelemetryWriter : ITelemetryWriter
    {
        private readonly MongoContext _context;

        internal TelemetryWriter(MongoContext context)
        {
            _context = context;
        }

        public async Task<FlightDocument> CreateFlightAsync(DateTime startTime, CancellationToken ct = default)
        {
            FlightDocument flight = new FlightDocument
            {
                StartTime = startTime,
                Status = FlightStatus.Open,
            };

            await _context.Flights.InsertOneAsync(flight, cancellationToken: ct);
            return flight;
        }

        public async Task CloseFlightAsync(string flightId, DateTime endTime, CancellationToken ct = default)
        {
            // Sum the array sizes of the flight's buckets, per field.
            BsonDocument match = new BsonDocument("$match",
                new BsonDocument("flightId", new ObjectId(flightId)));
            BsonDocument group = new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$field" },
                { "count", new BsonDocument("$sum", new BsonDocument("$size", "$values")) },
            });

            PipelineDefinition<TelemetryBucketDocument, BsonDocument> pipeline =
                PipelineDefinition<TelemetryBucketDocument, BsonDocument>.Create(new BsonDocument[] { match, group });

            List<BsonDocument> rows = await _context.TelemetryBuckets
                .Aggregate(pipeline, cancellationToken: ct)
                .ToListAsync(ct);

            Dictionary<string, long> counts = new Dictionary<string, long>();
            foreach (BsonDocument row in rows)
            {
                counts[row["_id"].AsString] = row["count"].ToInt64();
            }

            UpdateResult result = await _context.Flights.UpdateOneAsync(
                Builders<FlightDocument>.Filter.Eq(x => x.Id, flightId),
                Builders<FlightDocument>.Update
                    .Set(x => x.EndTime, endTime)
                    .Set(x => x.Status, FlightStatus.Closed)
                    .Set(x => x.SampleCounts, counts),
                cancellationToken: ct);

            if (result.MatchedCount == 0)
                throw new InvalidOperationException($"Flight '{flightId}' does not exist.");
        }

        public async Task WriteSamplesAsync(
            string flightId,
            string field,
            IReadOnlyList<TelemetrySample> samples,
            CancellationToken ct = default)
        {
            // Group by slab. Samples that are not strictly later than the previous kept
            // sample (or are before the epoch) are dropped silently.
            SortedDictionary<int, SlabBatch> bySlab = new SortedDictionary<int, SlabBatch>();
            long lastMicros = long.MinValue;

            foreach (TelemetrySample sample in samples)
            {
                long micros = SlabMath.MicrosSinceEpoch(sample.Timestamp);
                if (micros < 0 || micros <= lastMicros)
                    continue;

                lastMicros = micros;
                int slab = SlabMath.SlabOf(micros);

                if (!bySlab.TryGetValue(slab, out SlabBatch? batch))
                {
                    batch = new SlabBatch();
                    bySlab[slab] = batch;
                }

                batch.Offsets.Add((int)(micros - SlabMath.SlabStartMicros(slab)));
                batch.Values.Add(sample.Value);
            }

            if (bySlab.Count == 0)
                return;

            FilterDefinitionBuilder<TelemetryBucketDocument> filter = Builders<TelemetryBucketDocument>.Filter;
            UpdateDefinitionBuilder<TelemetryBucketDocument> update = Builders<TelemetryBucketDocument>.Update;
            List<WriteModel<TelemetryBucketDocument>> models = new List<WriteModel<TelemetryBucketDocument>>();

            foreach (KeyValuePair<int, SlabBatch> entry in bySlab)
            {
                int slab = entry.Key;
                SlabBatch batch = entry.Value;

                // Apply only if the last stored offset in the slab is lower than this batch's first offset.
                BsonDocument lastIsLower = new BsonDocument("$expr", new BsonDocument("$lt", new BsonArray
                {
                    new BsonDocument("$arrayElemAt", new BsonArray { "$usFromBucketStart", -1 }),
                    batch.Offsets[0],
                }));

                FilterDefinition<TelemetryBucketDocument> modelFilter = filter.And(
                    filter.Eq(x => x.FlightId, flightId),
                    filter.Eq(x => x.Field, field),
                    filter.Eq(x => x.Slab, slab),
                    new BsonDocumentFilterDefinition<TelemetryBucketDocument>(lastIsLower));

                UpdateDefinition<TelemetryBucketDocument> modelUpdate = update
                    .SetOnInsert(x => x.BucketStart, SlabMath.FromMicrosSinceEpoch(SlabMath.SlabStartMicros(slab)))
                    .PushEach(x => x.UsFromBucketStart, batch.Offsets)
                    .PushEach(x => x.Values, batch.Values);

                models.Add(new UpdateOneModel<TelemetryBucketDocument>(modelFilter, modelUpdate) { IsUpsert = true });
            }

            try
            {
                await _context.TelemetryBuckets.BulkWriteAsync(
                    models, new BulkWriteOptions { IsOrdered = false }, ct);
            }
            catch (MongoBulkWriteException<TelemetryBucketDocument> ex)
                when (ex.WriteErrors.All(e => e.Category == ServerErrorCategory.DuplicateKey))
            {
                // The condition failed for these slabs, so the upsert tried to insert a bucket
                // that already exists and hit the unique index. That is the intended "skip".
            }
        }

        private sealed class SlabBatch
        {
            public List<int> Offsets { get; } = new List<int>();

            public List<double> Values { get; } = new List<double>();
        }
    }
}