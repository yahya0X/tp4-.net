using MovieRental.Data;

namespace MovieRental.Repositories
{
    public class CatalogRepository<T> : GenericRepository<T> where T : class
    {
        public CatalogRepository(CatalogDbContext context) : base(context) { }
    }
}
