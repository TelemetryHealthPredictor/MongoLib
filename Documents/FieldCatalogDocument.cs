using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MongoLib.Documents
{
    [BsonIgnoreExtraElements]
    public class FieldCatalogDocument
    {
        [BsonId]
        public ObjectId Id { get; set; }

        [BsonElement("field")]
        public string Field { get; set; } = string.Empty;

        [BsonElement("unit")]
        public string Unit { get; set; } = string.Empty;

        [BsonElement("kind")]
        public string Kind { get; set; } = string.Empty;

        [BsonElement("usedForTHP")]
        public bool UsedForTHP { get; set; }

        [BsonElement("rateHz")]
        public double RateHz { get; set; }
    }
}