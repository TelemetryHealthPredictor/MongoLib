using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    [BsonIgnoreExtraElements]
    public class FlightDocument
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

        [BsonElement("isNormal")]
        public bool IsNormal { get; set; }

        [BsonElement("source")]
        [BsonRepresentation(BsonType.String)]
        public FlightSource Source { get; set; }

        [BsonElement("usedForBaseline")]
        public bool UsedForBaseline { get; set; }
    }
}
