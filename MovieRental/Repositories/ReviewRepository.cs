using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly IMongoCollection<Review> _reviews;

        public ReviewRepository(IMongoClient client, IConfiguration config)
        {
            var database = client.GetDatabase(config["MongoDb:DatabaseName"] ?? "MovieRentalReviews");
            _reviews = database.GetCollection<Review>(config["MongoDb:ReviewsCollection"] ?? "reviews");
        }

        public async Task<List<Review>> GetByMovieAsync(int movieId)
            => await _reviews
                .Find(r => r.MovieId == movieId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();

        public async Task<double?> GetAverageRatingAsync(int movieId)
        {
            var result = await _reviews.Aggregate()
                .Match(r => r.MovieId == movieId)
                .Group(r => r.MovieId, g => new { Average = g.Average(x => x.Rating) })
                .FirstOrDefaultAsync();

            return result?.Average;
        }

        public async Task AddAsync(Review review) => await _reviews.InsertOneAsync(review);
    }
}
