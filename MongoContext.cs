using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoLib.Documents;

namespace MongoLib
{
    internal sealed class MongoContext
    {
        public const string FlightsCollectionName = "flights";
        public const string FieldCatalogCollectionName = "field_catalog";
        public const string TelemetryPacketsCollectionName = "telemetry_packets";
        public const string HealthUpdatesCollectionName = "health_updates";
        public const string HealthAlertsCollectionName = "health_alerts";

        public IMongoDatabase Database { get; }

        public IMongoCollection<FlightDocument> Flights { get; }

        public IMongoCollection<FieldCatalogDocument> FieldCatalog { get; }

        public IMongoCollection<TelemetryPacketDocument> TelemetryPackets { get; }

        public IMongoCollection<HealthUpdateBatchDocument> HealthUpdates { get; }

        public IMongoCollection<HealthAlertDocument> HealthAlerts { get; }

        public MongoContext(IMongoClient client, IOptions<MongoOptions> options)
        {
            Database = client.GetDatabase(options.Value.DatabaseName);
            Flights = Database.GetCollection<FlightDocument>(FlightsCollectionName);
            FieldCatalog = Database.GetCollection<FieldCatalogDocument>(FieldCatalogCollectionName);
            TelemetryPackets = Database.GetCollection<TelemetryPacketDocument>(TelemetryPacketsCollectionName);
            HealthUpdates = Database.GetCollection<HealthUpdateBatchDocument>(HealthUpdatesCollectionName);
            HealthAlerts = Database.GetCollection<HealthAlertDocument>(HealthAlertsCollectionName);
        }
    }
}