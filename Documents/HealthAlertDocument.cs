using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ThpUtils.Enums;

namespace MongoLib.Documents
{
    [BsonIgnoreExtraElements]
    public class HealthAlertDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        [BsonElement("flightId")]
        public long FlightId { get; set; }

        [BsonElement("timestamp")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime Timestamp { get; set; }

        [BsonElement("newState")]
        [BsonRepresentation(BsonType.String)]
        public HealthState NewState { get; set; }

        [BsonElement("oldState")]
        [BsonRepresentation(BsonType.String)]
        public HealthState OldState { get; set; }

        [BsonElement("slowDriftParameters")]
        public string[]? SlowDriftParameters { get; set; }

        [BsonElement("suspiciousParameters")]
        public string[]? SuspiciousParameters { get; set; }
    }
}
