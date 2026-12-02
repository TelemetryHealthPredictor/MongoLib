using MongoDB.Driver;
using MongoLib.Documents;

namespace MongoLib.Init
{
    /// <summary>
    /// Makes sure the collections, indexes and catalog seed data exist.
    /// Every step is idempotent, so it is safe to call on every startup.
    /// <see cref="EnsureCreatedAsync"/> is for the ingest app (telemetry);
    /// <see cref="EnsureHealthCreatedAsync"/> is for THP (health updates and alerts).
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
            await EnsureCollectionsAsync(
                [
                    _context.Flights.CollectionNamespace.CollectionName,
                    _context.FieldCatalog.CollectionNamespace.CollectionName,
                    _context.TelemetryPackets.CollectionNamespace.CollectionName,
                ],
                ct);
            await EnsureIndexesAsync(ct);

            if (catalogSeed is not null)
                await SeedFieldCatalogAsync(catalogSeed, ct);
        }

        /// <summary>Makes sure the health_updates and health_alerts collections and their indexes exist.</summary>
        public async Task EnsureHealthCreatedAsync(CancellationToken ct = default)
        {
            await EnsureCollectionsAsync(
                [
                    _context.HealthUpdates.CollectionNamespace.CollectionName,
                    _context.HealthAlerts.CollectionNamespace.CollectionName,
                ],
                ct);

            // health_updates: find a flight's batches that overlap a time range.
            await _context.HealthUpdates.Indexes.CreateOneAsync(
                new CreateIndexModel<HealthUpdateBatchDocument>(
                    Builders<HealthUpdateBatchDocument>.IndexKeys
                        .Ascending(x => x.FlightId)
                        .Ascending(x => x.StartTime),
                    new CreateIndexOptions { Name = "ix_flight_startTime" }),
                cancellationToken: ct);

            // health_alerts: a flight's alerts in time order.
            await _context.HealthAlerts.Indexes.CreateOneAsync(
                new CreateIndexModel<HealthAlertDocument>(
                    Builders<HealthAlertDocument>.IndexKeys
                        .Ascending(x => x.FlightId)
                        .Ascending(x => x.Timestamp),
                    new CreateIndexOptions { Name = "ix_flight_timestamp" }),
                cancellationToken: ct);
        }

        private async Task EnsureCollectionsAsync(string[] required, CancellationToken ct)
        {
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
            IndexKeysDefinitionBuilder<TelemetryPacketDocument> packetKeys = Builders<TelemetryPacketDocument>.IndexKeys;
            await _context.TelemetryPackets.Indexes.CreateManyAsync(
                [
                new CreateIndexModel<TelemetryPacketDocument>(
                    packetKeys
                        .Ascending(x => x.FlightId)
                        .Ascending(x => x.Timestamp),
                    new CreateIndexOptions { Name = "ix_flight_timestamp" }),
                new CreateIndexModel<TelemetryPacketDocument>(
                    packetKeys
                        .Ascending(x => x.FlightId)
                        .Ascending(x => x.Fields)
                        .Ascending(x => x.Timestamp),
                    new CreateIndexOptions { Name = "ix_flight_fields_timestamp" }),
                ],
                ct);

            // flights: one document per flight ID (a repeated ID is skipped), and query by time range.
            IndexKeysDefinitionBuilder<FlightDocument> flightKeys = Builders<FlightDocument>.IndexKeys;
            await _context.Flights.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<FlightDocument>(
                        flightKeys.Ascending(x => x.FlightId),
                        new CreateIndexOptions { Unique = true, Name = "ux_flightId" }
                        ),
                    new CreateIndexModel<FlightDocument>(
                        flightKeys.Descending(x => x.StartTime),
                        new CreateIndexOptions { Name = "ix_startTime" }
                        ),
                    new CreateIndexModel<FlightDocument>(
                        flightKeys.Descending(x => x.EndTime),
                        new CreateIndexOptions { Name = "ix_endTime "}
                        )
                ],
                ct);

            // field_catalog: one document per field.
            IndexKeysDefinitionBuilder<FieldCatalogDocument> catalogKeys = Builders<FieldCatalogDocument>.IndexKeys;
            await _context.FieldCatalog.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<FieldCatalogDocument>(
                        catalogKeys.Ascending(x => x.Field),
                        new CreateIndexOptions { Unique = true, Name = "ux_field" }),
                ],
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