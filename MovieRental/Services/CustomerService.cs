using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class CustomerService : ICustomerService
    {
        private const int StandardMembershipId = 1;

        private readonly IGenericRepository<Customer> _customers;
        private readonly IRentalUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomerService(
            IGenericRepository<Customer> customers,
            IRentalUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _customers = customers;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        public async Task<List<CustomerListItemVm>> GetAllAsync()
            => await _customers.Query()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemVm
                {
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType!.DiscountPercent
                })
                .ToListAsync();

        public async Task<int?> GetCustomerIdAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            return user?.CustomerId;
        }

        public async Task<int> EnsureCustomerAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId)
                ?? throw new InvalidOperationException("Utilisateur introuvable.");

            if (user.CustomerId != null)
                return user.CustomerId.Value;

            var customer = (await _customers.FindAsync(c => c.UserId == userId)).FirstOrDefault();

            if (customer == null)
            {
                customer = new Customer
                {
                    Name = user.Email ?? user.Id,
                    Email = user.Email,
                    UserId = userId,
                    MembershipTypeId = StandardMembershipId
                };
                await _customers.AddAsync(customer);
                await _unitOfWork.SaveChangesAsync();
            }

            user.CustomerId = customer.Id;
            await _userManager.UpdateAsync(user);
            return customer.Id;
        }
    }
}
