using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    public static class FlightStatus
    {
        public const string Open = "open";
        public const string Closed = "closed";
    }

    [BsonIgnoreExtraElements]
    public class FlightDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        [BsonElement("startTime")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        /// <summary>Null while the flight is still open.</summary>
        [BsonElement("endTime")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? EndTime { get; set; }

        [BsonElement("status")]
        public string Status { get; set; } = FlightStatus.Open;

        /// <summary>Number of samples written per field.</summary>
        [BsonElement("sampleCounts")]
        public Dictionary<string, long> SampleCounts { get; set; } = new();
    }
}
