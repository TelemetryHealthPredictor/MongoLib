using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    /// <summary>One health update (one THP result), stored inside a <see cref="HealthUpdateBatchDocument"/>.</summary>
    public class HealthUpdateEntry
    {
        /// <summary>Timestamp of the frame the result was computed from.</summary>
        [BsonElement("timestamp")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime Timestamp { get; set; }

        /// <summary>Health score, 0–100.</summary>
        [BsonElement("healthScore")]
        public int HealthScore { get; set; }

        /// <summary>Health state as text (Normal, Watch, Alert, Critical).</summary>
        [BsonElement("state")]
        public string State { get; set; } = string.Empty;
    }
}
