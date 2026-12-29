using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    [BsonIgnoreExtraElements]
    public class HealthUpdateBatchDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        [BsonElement("flightId")]
        public long FlightId { get; set; }

        [BsonElement("startTime")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        [BsonElement("endTime")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime EndTime { get; set; }

        [BsonElement("updates")]
        public HealthUpdateEntry[] Updates { get; set; } = Array.Empty<HealthUpdateEntry>();
    }
}
