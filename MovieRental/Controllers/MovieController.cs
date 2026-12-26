using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class MovieController : Controller
    {
        private const int PageSize = 5;

        private readonly IMovieService _movieService;
        private readonly IGenreService _genreService;
        private readonly IReviewService _reviewService;

        public MovieController(IMovieService movieService, IGenreService genreService, IReviewService reviewService)
        {
            _movieService = movieService;
            _genreService = genreService;
            _reviewService = reviewService;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index(string? keyword, Guid? genreId, bool onlyAvailable = false)
        {
            await LoadGenresAsync(genreId);
            ViewBag.Keyword = keyword;
            ViewBag.OnlyAvailable = onlyAvailable;
            return View(await _movieService.SearchAsync(keyword, genreId, onlyAvailable));
        }

        [AllowAnonymous]
        public async Task<IActionResult> ParGenre(string nom)
        {
            ViewBag.GenreName = nom;
            return View(await _movieService.GetByGenreNameAsync(nom));
        }

        [AllowAnonymous]
        public async Task<IActionResult> Disponibles(Guid? genreId, int numero = 1)
        {
            var genres = await _genreService.GetAllAsync();
            var selected = genreId ?? genres.FirstOrDefault()?.Id ?? Guid.Empty;

            ViewBag.Genres = new SelectList(genres, "Id", "Name", selected);
            ViewBag.GenreId = selected;
            return View(await _movieService.GetAvailableByGenreAsync(selected, numero, PageSize));
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _movieService.GetByIdAsync(id);
            if (movie == null)
                return NotFound();

            return View(new MovieDetailsVm
            {
                Movie = movie,
                Reviews = await _reviewService.GetForMovieAsync(id),
                NewReview = new ReviewInputModel { MovieId = id }
            });
        }

        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,ImageUrl,GenreId")] Movie movie)
        {
            await ValidateGenreAsync(movie.GenreId);
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            await _movieService.CreateAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _movieService.GetByIdAsync(id);
            if (movie == null)
                return NotFound();

            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,ImageUrl,GenreId")] Movie movie)
        {
            if (id != movie.Id)
                return NotFound();

            await ValidateGenreAsync(movie.GenreId);
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            return await _movieService.UpdateAsync(movie) ? RedirectToAction(nameof(Index)) : NotFound();
        }

        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _movieService.GetByIdAsync(id);
            return movie == null ? NotFound() : View(movie);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _movieService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateGenreAsync(Guid genreId)
        {
            if (await _genreService.GetByIdAsync(genreId) == null)
            {
                ModelState.Remove(nameof(Movie.GenreId));
                ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            }
        }

        private async Task LoadGenresAsync(Guid? selected = null)
            => ViewBag.Genres = new SelectList(await _genreService.GetAllAsync(), "Id", "Name", selected);
    }
}
