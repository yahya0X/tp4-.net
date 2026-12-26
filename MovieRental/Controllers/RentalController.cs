using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    [Authorize]
    public class RentalController : Controller
    {
        private readonly IRentalService _rentalService;
        private readonly ICustomerService _customerService;
        private readonly UserManager<ApplicationUser> _userManager;

        public RentalController(
            IRentalService rentalService,
            ICustomerService customerService,
            UserManager<ApplicationUser> userManager)
        {
            _rentalService = rentalService;
            _customerService = customerService;
            _userManager = userManager;
        }

        [HttpPost("Rental/Louer/{movieId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Louer(int movieId)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _rentalService.RentAsync(userId, movieId);

            TempData[result.Success ? "Success" : "Error"] = result.Message;
            return RedirectToAction(nameof(MesLocations));
        }

        public async Task<IActionResult> MesLocations()
        {
            var customerId = await GetCustomerIdAsync();
            var rentals = customerId == null
                ? new List<RentalHistoryVm>()
                : await _rentalService.GetRentalHistoryAsync(customerId.Value);

            return View(rentals);
        }

        public async Task<IActionResult> Dernieres(int n = 3)
        {
            var customerId = await GetCustomerIdAsync();
            var rentals = customerId == null
                ? new List<RentalHistoryVm>()
                : await _rentalService.GetLastRentalsAsync(customerId.Value, Math.Clamp(n, 1, 50));

            return View(nameof(MesLocations), rentals);
        }

        public async Task<IActionResult> Details(int id)
        {
            var customerId = await GetCustomerIdAsync();
            if (customerId == null)
                return NotFound();

            var rental = await _rentalService.GetDetailsAsync(id, customerId.Value);
            return rental == null ? NotFound() : View(rental);
        }

        private Task<int?> GetCustomerIdAsync()
            => _customerService.GetCustomerIdAsync(_userManager.GetUserId(User)!);
    }
}
