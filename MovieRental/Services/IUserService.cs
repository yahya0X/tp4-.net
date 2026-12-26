using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IUserService
    {
        Task<List<UserListItemVm>> GetUsersAsync();
    }
}
