using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class UserManagementController : Controller
    {
        private readonly IUserService _userService;

        public UserManagementController(IUserService userService) => _userService = userService;

        public async Task<IActionResult> Index() => View(await _userService.GetUsersAsync());
    }
}
