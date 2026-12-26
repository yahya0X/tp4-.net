using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class StatsController : Controller
    {
        private readonly IMovieService _movieService;
        private readonly IGenreService _genreService;
        private readonly IRentalService _rentalService;

        public StatsController(IMovieService movieService, IGenreService genreService, IRentalService rentalService)
        {
            _movieService = movieService;
            _genreService = genreService;
            _rentalService = rentalService;
        }

        public async Task<IActionResult> Index()
        {
            var genres = await _genreService.GetAllAsync();
            var genreId = genres.FirstOrDefault()?.Id ?? Guid.Empty;

            return View(new StatsVm
            {
                SortedMovies = await _movieService.GetAllSortedAsync(),
                MovieList = await _movieService.GetMovieListAsync(),
                MovieCountByGenre = await _genreService.GetMovieCountByGenreAsync(),
                MostRented = await _rentalService.GetMostRentedMoviesAsync(5),
                NeverRented = await _rentalService.GetNeverRentedMoviesAsync(),
                AverageRentalsPerCustomer = await _rentalService.GetAverageRentalsPerCustomerAsync(),
                DeferredSql = _movieService.GetDeferredSql(genreId, 2, 5),
                ImmediateSql = _movieService.GetImmediateSql()
            });
        }
    }
}
