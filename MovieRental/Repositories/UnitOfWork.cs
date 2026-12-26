using MovieRental.Data;

namespace MovieRental.Repositories
{
    public class CatalogUnitOfWork : ICatalogUnitOfWork
    {
        private readonly CatalogDbContext _context;

        public CatalogUnitOfWork(CatalogDbContext context) => _context = context;

        public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
    }

    public class RentalUnitOfWork : IRentalUnitOfWork
    {
        private readonly RentalDbContext _context;

        public RentalUnitOfWork(RentalDbContext context) => _context = context;

        public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
    }
}
