using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class RentalService : IRentalService
    {
        private readonly IGenericRepository<Rental> _rentals;
        private readonly IGenericRepository<Customer> _customers;
        private readonly IMovieRepository _movies;
        private readonly ICustomerService _customerService;
        private readonly ICatalogUnitOfWork _catalogUnitOfWork;
        private readonly IRentalUnitOfWork _rentalUnitOfWork;
        private readonly ILogger<RentalService> _logger;

        public RentalService(
            IGenericRepository<Rental> rentals,
            IGenericRepository<Customer> customers,
            IMovieRepository movies,
            ICustomerService customerService,
            ICatalogUnitOfWork catalogUnitOfWork,
            IRentalUnitOfWork rentalUnitOfWork,
            ILogger<RentalService> logger)
        {
            _rentals = rentals;
            _customers = customers;
            _movies = movies;
            _customerService = customerService;
            _catalogUnitOfWork = catalogUnitOfWork;
            _rentalUnitOfWork = rentalUnitOfWork;
            _logger = logger;
        }

        public async Task<RentalResult> RentAsync(string userId, int movieId)
        {
            var movie = await _movies.GetByIdAsync(movieId);

            if (movie == null)
                return new RentalResult(false, "Film introuvable.");

            if (!movie.IsAvailable)
                return new RentalResult(false, "Ce film est déjà loué, il n'est pas disponible.");

            var customerId = await _customerService.EnsureCustomerAsync(userId);

            movie.IsAvailable = false;
            try
            {
                await _catalogUnitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
            }

            try
            {
                await _rentals.AddAsync(new Rental
                {
                    MovieId = movieId,
                    CustomerId = customerId,
                    RentedAt = DateTime.UtcNow
                });
                await _rentalUnitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Location du film {MovieId} impossible, compensation.", movieId);
                movie.IsAvailable = true;
                await _catalogUnitOfWork.SaveChangesAsync();
                return new RentalResult(false, "La location a échoué, le film a été remis à disposition.");
            }

            return new RentalResult(true, "Location enregistrée avec succès.");
        }

        public async Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId)
        {
            var rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            return await AddTitlesAsync(rentals);
        }

        public async Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n)
        {
            var rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .Take(n)
                .ToListAsync();

            return await AddTitlesAsync(rentals);
        }

        public async Task<RentalHistoryVm?> GetDetailsAsync(int rentalId, int customerId)
        {
            var rentals = await _rentals.FindAsync(r => r.Id == rentalId && r.CustomerId == customerId);
            return (await AddTitlesAsync(rentals)).FirstOrDefault();
        }

        public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
        {
            var counts = await _rentals.Query()
                .GroupBy(r => r.MovieId)
                .Select(group => new { MovieId = group.Key, Count = group.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.MovieId)
                .Take(top)
                .ToListAsync();

            var titles = await GetTitlesAsync(counts.Select(x => x.MovieId).ToList());

            return counts
                .Select(x => new MostRentedMovieVm
                {
                    MovieTitle = titles.GetValueOrDefault(x.MovieId, "Film supprimé"),
                    RentalCount = x.Count
                })
                .ToList();
        }

        public async Task<List<Movie>> GetNeverRentedMoviesAsync()
        {
            var rentedIds = await _rentals.Query()
                .Select(r => r.MovieId)
                .Distinct()
                .ToListAsync();

            return await _movies.Query()
                .Include(m => m.Genre)
                .Where(m => !rentedIds.Contains(m.Id))
                .OrderBy(m => m.Name)
                .ToListAsync();
        }

        public async Task<double> GetAverageRentalsPerCustomerAsync()
        {
            var counts = await _customers.Query()
                .Select(c => c.Rentals.Count())
                .ToListAsync();

            return counts.DefaultIfEmpty(0).Average();
        }

        private async Task<Dictionary<int, string>> GetTitlesAsync(List<int> movieIds)
            => await _movies.Query()
                .Where(m => movieIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name);

        private async Task<List<RentalHistoryVm>> AddTitlesAsync(List<Rental> rentals)
        {
            var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId).Distinct().ToList());

            return rentals
                .Select(r => new RentalHistoryVm
                {
                    RentalId = r.Id,
                    MovieTitle = titles.GetValueOrDefault(r.MovieId, "Film supprimé"),
                    RentedAt = r.RentedAt
                })
                .ToList();
        }
    }
}
