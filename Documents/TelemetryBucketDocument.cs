using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    /// <summary>One document per (flightId, field, slab, part).</summary>
    [BsonIgnoreExtraElements]
    public class TelemetryBucketDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        [BsonElement("flightId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string FlightId { get; set; } = string.Empty;

        [BsonElement("field")]
        public string Field { get; set; } = string.Empty;

        [BsonElement("slab")]
        public int Slab { get; set; }

        [BsonElement("bucketStart")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime BucketStart { get; set; }

        /// <summary>Continuation index when a slab is split across several documents.</summary>
        [BsonElement("part")]
        public int Part { get; set; }

        [BsonElement("numValues")]
        public int NumValues { get; set; }

        /// <summary>Microsecond offset of each sample from <see cref="BucketStart"/>.</summary>
        [BsonElement("usFromBucketStart")]
        public int[] UsFromBucketStart { get; set; } = Array.Empty<int>();

        /// <summary>Sample values; same length and order as <see cref="UsFromBucketStart"/>.</summary>
        [BsonElement("values")]
        public double[] Values { get; set; } = Array.Empty<double>();
    }
}