using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    /// <summary>One change of a flight's health state (worse or better).</summary>
    [BsonIgnoreExtraElements]
    public class HealthAlertDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        /// <summary>The flight's own ID (<see cref="FlightDocument.FlightId"/>), not its Mongo Id.</summary>
        [BsonElement("flightId")]
        public long FlightId { get; set; }

        /// <summary>Timestamp of the frame where the state changed.</summary>
        [BsonElement("timestamp")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime Timestamp { get; set; }

        /// <summary>State after the change, as text.</summary>
        [BsonElement("newState")]
        public string NewState { get; set; } = string.Empty;

        /// <summary>State before the change, as text.</summary>
        [BsonElement("oldState")]
        public string OldState { get; set; } = string.Empty;

        /// <summary>CUSUM anomalies. Null if the state improved.</summary>
        [BsonElement("slowDriftParameters")]
        public string[]? SlowDriftParameters { get; set; }

        /// <summary>Mahalanobis anomalies. Null if the state improved.</summary>
        [BsonElement("suspiciousParameters")]
        public string[]? SuspiciousParameters { get; set; }
    }
}
