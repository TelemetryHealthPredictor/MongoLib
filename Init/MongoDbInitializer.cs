using MongoDB.Driver;
using MongoLib.Documents;

namespace MongoLib.Init
{
    /// <summary>
    /// Makes sure the collections, indexes and catalog seed data exist.
    /// Every step is idempotent, so it is safe to call on every startup.
    /// Intended to be called only by the ingest app.
    /// </summary>
    public class MongoDbInitializer
    {
        private const int NamespaceExistsCode = 48;

        private readonly MongoContext _context;

        internal MongoDbInitializer(MongoContext context)
        {
            _context = context;
        }

        public async Task EnsureCreatedAsync(
            IEnumerable<FieldCatalogDocument>? catalogSeed = null,
            CancellationToken ct = default)
        {
            await EnsureCollectionsAsync(ct);
            await EnsureIndexesAsync(ct);

            if (catalogSeed is not null)
                await SeedFieldCatalogAsync(catalogSeed, ct);
        }

        private async Task EnsureCollectionsAsync(CancellationToken ct)
        {
            string[] required = new string[]
            {
                _context.Flights.CollectionNamespace.CollectionName,
                _context.FieldCatalog.CollectionNamespace.CollectionName,
                _context.TelemetryBuckets.CollectionNamespace.CollectionName,
            };

            using IAsyncCursor<string> cursor = await _context.Database.ListCollectionNamesAsync(cancellationToken: ct);
            HashSet<string> existing = (await cursor.ToListAsync(ct)).ToHashSet();

            foreach (string name in required.Where(n => !existing.Contains(n)))
            {
                try
                {
                    await _context.Database.CreateCollectionAsync(name, cancellationToken: ct);
                }
                catch (MongoCommandException ex) when (ex.Code == NamespaceExistsCode)
                {
                    // Created by another process between the check and the create; fine.
                }
            }
        }

        private async Task EnsureIndexesAsync(CancellationToken ct)
        {
            // telemetry_buckets: one document per (flight, field, slab, part).
            // The unique index is what makes re-delivered inserts safe.
            IndexKeysDefinitionBuilder<TelemetryBucketDocument> bucketKeys = Builders<TelemetryBucketDocument>.IndexKeys;
            await _context.TelemetryBuckets.Indexes.CreateManyAsync(
                new CreateIndexModel<TelemetryBucketDocument>[]
                {
                    new CreateIndexModel<TelemetryBucketDocument>(
                        bucketKeys
                            .Ascending(x => x.FlightId)
                            .Ascending(x => x.Field)
                            .Ascending(x => x.Slab)
                            .Ascending(x => x.Part),
                        new CreateIndexOptions { Unique = true, Name = "ux_flight_field_slab_part" }),
                },
                ct);

            // flights: find the open flight on startup, and query by time range.
            IndexKeysDefinitionBuilder<FlightDocument> flightKeys = Builders<FlightDocument>.IndexKeys;
            await _context.Flights.Indexes.CreateManyAsync(
                new CreateIndexModel<FlightDocument>[]
                {
                    new CreateIndexModel<FlightDocument>(
                        flightKeys.Ascending(x => x.Status),
                        new CreateIndexOptions { Name = "ix_status" }),
                    new CreateIndexModel<FlightDocument>(
                        flightKeys.Descending(x => x.StartTime),
                        new CreateIndexOptions { Name = "ix_startTime" }),
                },
                ct);

            // field_catalog: one document per field.
            IndexKeysDefinitionBuilder<FieldCatalogDocument> catalogKeys = Builders<FieldCatalogDocument>.IndexKeys;
            await _context.FieldCatalog.Indexes.CreateManyAsync(
                new CreateIndexModel<FieldCatalogDocument>[]
                {
                    new CreateIndexModel<FieldCatalogDocument>(
                        catalogKeys.Ascending(x => x.Field),
                        new CreateIndexOptions { Unique = true, Name = "ux_field" }),
                },
                ct);
        }

        private async Task SeedFieldCatalogAsync(IEnumerable<FieldCatalogDocument> seed, CancellationToken ct)
        {
            FilterDefinitionBuilder<FieldCatalogDocument> filter = Builders<FieldCatalogDocument>.Filter;
            UpdateDefinitionBuilder<FieldCatalogDocument> update = Builders<FieldCatalogDocument>.Update;

            // Upsert with $set instead of replacing the document: a replacement would
            // carry the default (empty) _id and collide with the existing document's _id.
            List<UpdateOneModel<FieldCatalogDocument>> models = seed
                .Select(d => new UpdateOneModel<FieldCatalogDocument>(
                    filter.Eq(x => x.Field, d.Field),
                    update
                        .Set(x => x.Unit, d.Unit)
                        .Set(x => x.Kind, d.Kind)
                        .Set(x => x.UsedForTHP, d.UsedForTHP)
                        .Set(x => x.RateHz, d.RateHz))
                { IsUpsert = true })
                .ToList();

            if (models.Count == 0)
                return;

            await _context.FieldCatalog.BulkWriteAsync(models, new BulkWriteOptions { IsOrdered = false }, ct);
        }
    }
}