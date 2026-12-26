using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class GenreController : Controller
    {
        private readonly IGenreService _genreService;
        private readonly IMovieService _movieService;

        public GenreController(IGenreService genreService, IMovieService movieService)
        {
            _genreService = genreService;
            _movieService = movieService;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index() => View(await _genreService.GetAllAsync());

        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            var genre = await _genreService.GetByIdAsync(id);
            if (genre == null)
                return NotFound();

            return View(new GenreDetailsVm
            {
                Genre = genre,
                Movies = await _movieService.GetByGenreIdAsync(id)
            });
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Genre genre)
        {
            if (!ModelState.IsValid)
                return View(genre);

            await _genreService.CreateAsync(genre);
            TempData["Success"] = "Genre créé.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(Guid id)
        {
            var genre = await _genreService.GetByIdAsync(id);
            return genre == null ? NotFound() : View(genre);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
        {
            if (id != genre.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(genre);

            return await _genreService.UpdateAsync(genre) ? RedirectToAction(nameof(Index)) : NotFound();
        }

        public async Task<IActionResult> Delete(Guid id)
        {
            var genre = await _genreService.GetByIdAsync(id);
            if (genre == null)
                return NotFound();

            ViewBag.CanDelete = await _genreService.CanDeleteGenreAsync(id);
            return View(genre);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            if (!await _genreService.DeleteAsync(id))
                TempData["Error"] = "Suppression impossible : le genre contient des films ou n'existe plus.";

            return RedirectToAction(nameof(Index));
        }
    }
}
