using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IReviewService
    {
        Task<ReviewListVm> GetForMovieAsync(int movieId);
        Task<bool> AddAsync(ReviewInputModel input);
    }
}
