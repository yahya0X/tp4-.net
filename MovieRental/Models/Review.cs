using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MovieRental.Models
{
    public class Review
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("movieId")]
        public int MovieId { get; set; }

        [BsonElement("author")]
        public string Author { get; set; } = "";

        [BsonElement("rating")]
        public int Rating { get; set; }

        [BsonElement("comment")]
        [BsonIgnoreIfNull]
        public string? Comment { get; set; }

        [BsonElement("tags")]
        public List<string> Tags { get; set; } = new();

        [BsonElement("spoiler")]
        [BsonIgnoreIfNull]
        public bool? Spoiler { get; set; }

        [BsonElement("language")]
        [BsonIgnoreIfNull]
        public string? Language { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonExtraElements]
        public BsonDocument? ExtraElements { get; set; }
    }
}
