using MongoDB.Driver;
using MongoLib.Documents;

namespace MongoLib.Init
{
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

        public async Task EnsureHealthCreatedAsync(CancellationToken ct = default)
        {
            await EnsureCollectionsAsync(
                [
                    _context.HealthUpdates.CollectionNamespace.CollectionName,
                    _context.HealthAlerts.CollectionNamespace.CollectionName,
                ],
                ct);

            await _context.HealthUpdates.Indexes.CreateOneAsync(
                new CreateIndexModel<HealthUpdateBatchDocument>(
                    Builders<HealthUpdateBatchDocument>.IndexKeys
                        .Ascending(x => x.FlightId)
                        .Ascending(x => x.StartTime),
                    new CreateIndexOptions { Name = "ix_flight_startTime" }),
                cancellationToken: ct);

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