using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    /// <summary></summary>
    [BsonIgnoreExtraElements]
    public class TelemetryPacketDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        /// <summary>The flight's own ID (<see cref="FlightDocument.FlightId"/>), not its Mongo Id.</summary>
        [BsonElement("flightId")]
        public long FlightId { get; set; }

        /// <summary>
        /// Names of the fields whose <see cref="Values"/> are in the packet, in the same order.
        /// </summary>
        [BsonElement("fields")]
        public string[] Fields { get; set; } = Array.Empty<string>();

        /// <summary>Timestamp of all the <see cref="Values"/>.</summary>
        [BsonElement("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>Packet values; same length and order as <see cref="Fields"/>.</summary>
        [BsonElement("values")]
        public double[] Values { get; set; } = Array.Empty<double>();
    }
}