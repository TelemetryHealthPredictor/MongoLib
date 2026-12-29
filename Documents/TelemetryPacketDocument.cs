using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    [BsonIgnoreExtraElements]
    public class TelemetryPacketDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        [BsonElement("flightId")]
        public long FlightId { get; set; }

        [BsonElement("fields")]
        public string[] Fields { get; set; } = Array.Empty<string>();

        [BsonElement("timestamp")]
        public DateTime Timestamp { get; set; }

        [BsonElement("values")]
        public double[] Values { get; set; } = Array.Empty<double>();
    }
}