using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class ReviewService : IReviewService
    {
        private readonly IReviewRepository _reviews;
        private readonly ILogger<ReviewService> _logger;

        public ReviewService(IReviewRepository reviews, ILogger<ReviewService> logger)
        {
            _reviews = reviews;
            _logger = logger;
        }

        public async Task<ReviewListVm> GetForMovieAsync(int movieId)
        {
            try
            {
                return new ReviewListVm
                {
                    Reviews = await _reviews.GetByMovieAsync(movieId),
                    Average = await _reviews.GetAverageRatingAsync(movieId)
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lecture des avis impossible pour le film {MovieId}.", movieId);
                return new ReviewListVm { Error = "Les avis sont momentanément indisponibles." };
            }
        }

        public async Task<bool> AddAsync(ReviewInputModel input)
        {
            var review = new Review
            {
                MovieId = input.MovieId,
                Author = input.Author.Trim(),
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                Tags = (input.Tags ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                Spoiler = input.Spoiler ? true : null,
                Language = string.IsNullOrWhiteSpace(input.Language) ? null : input.Language.Trim()
            };

            try
            {
                await _reviews.AddAsync(review);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Enregistrement de l'avis impossible.");
                return false;
            }
        }
    }
}
