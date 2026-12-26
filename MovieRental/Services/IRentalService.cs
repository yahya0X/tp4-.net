using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IRentalService
    {
        Task<RentalResult> RentAsync(string userId, int movieId);
        Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId);
        Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n);
        Task<RentalHistoryVm?> GetDetailsAsync(int rentalId, int customerId);
        Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
        Task<List<Movie>> GetNeverRentedMoviesAsync();
        Task<double> GetAverageRentalsPerCustomerAsync();
    }
}
