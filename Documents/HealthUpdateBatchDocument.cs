using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    /// <summary>
    /// A batch of consecutive health updates of one flight.
    /// To read a time range [from, to], select the batches that overlap it
    /// (<see cref="StartTime"/> &lt;= to and <see cref="EndTime"/> &gt;= from), then drop the updates outside it.
    /// </summary>
    [BsonIgnoreExtraElements]
    public class HealthUpdateBatchDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        /// <summary>The flight's own ID (<see cref="FlightDocument.FlightId"/>), not its Mongo Id.</summary>
        [BsonElement("flightId")]
        public long FlightId { get; set; }

        /// <summary>Timestamp of the earliest update in <see cref="Updates"/>.</summary>
        [BsonElement("startTime")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        /// <summary>Timestamp of the latest update in <see cref="Updates"/>.</summary>
        [BsonElement("endTime")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime EndTime { get; set; }

        /// <summary>The updates, in the order they were written.</summary>
        [BsonElement("updates")]
        public HealthUpdateEntry[] Updates { get; set; } = Array.Empty<HealthUpdateEntry>();
    }
}
