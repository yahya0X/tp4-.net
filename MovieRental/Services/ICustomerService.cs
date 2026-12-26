using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface ICustomerService
    {
        Task<List<CustomerListItemVm>> GetAllAsync();
        Task<int?> GetCustomerIdAsync(string userId);
        Task<int> EnsureCustomerAsync(string userId);
    }
}
