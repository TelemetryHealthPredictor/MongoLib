using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ThpUtils.Enums;

namespace MongoLib.Documents
{
    public class HealthUpdateEntry
    {
        [BsonElement("timestamp")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime Timestamp { get; set; }

        [BsonElement("healthScore")]
        public int HealthScore { get; set; }

        [BsonElement("state")]
        [BsonRepresentation(BsonType.String)]
        public HealthState State { get; set; }
    }
}
