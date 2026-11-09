using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoLib.Documents;

namespace MongoLib
{
    internal sealed class MongoContext
    {
        public const string FlightsCollectionName = "flights";
        public const string FieldCatalogCollectionName = "field_catalog";
        public const string TelemetryBucketsCollectionName = "telemetry_buckets";

        public MongoContext(IMongoClient client, IOptions<MongoOptions> options)
        {
            Database = client.GetDatabase(options.Value.DatabaseName);
            Flights = Database.GetCollection<FlightDocument>(FlightsCollectionName);
            FieldCatalog = Database.GetCollection<FieldCatalogDocument>(FieldCatalogCollectionName);
            TelemetryBuckets = Database.GetCollection<TelemetryBucketDocument>(TelemetryBucketsCollectionName);
        }

        public IMongoDatabase Database { get; }

        public IMongoCollection<FlightDocument> Flights { get; }

        public IMongoCollection<FieldCatalogDocument> FieldCatalog { get; }

        public IMongoCollection<TelemetryBucketDocument> TelemetryBuckets { get; }
    }
}