using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    [Authorize]
    public class ReviewController : Controller
    {
        private readonly IReviewService _reviewService;
        private readonly IMovieService _movieService;

        public ReviewController(IReviewService reviewService, IMovieService movieService)
        {
            _reviewService = reviewService;
            _movieService = movieService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "NewReview")] ReviewInputModel input)
        {
            if (await _movieService.GetByIdAsync(input.MovieId) == null)
                return NotFound();

            if (!ModelState.IsValid)
                TempData["Error"] = "Avis invalide : vérifiez le nom, la note et le commentaire.";
            else if (await _reviewService.AddAsync(input))
                TempData["Success"] = "Merci, votre avis a été enregistré.";
            else
                TempData["Error"] = "Impossible d'enregistrer l'avis pour le moment.";

            return RedirectToAction("Details", "Movie", new { id = input.MovieId });
        }
    }
}
