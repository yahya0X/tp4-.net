using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserService(UserManager<ApplicationUser> userManager) => _userManager = userManager;

        public async Task<List<UserListItemVm>> GetUsersAsync()
            => await _userManager.Users
                .OrderBy(u => u.Email)
                .Select(u => new UserListItemVm { Email = u.Email!, City = u.City })
                .ToListAsync();
    }
}
