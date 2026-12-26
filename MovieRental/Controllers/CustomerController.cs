using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customerService;

        public CustomerController(ICustomerService customerService) => _customerService = customerService;

        public async Task<IActionResult> Index() => View(await _customerService.GetAllAsync());
    }
}
