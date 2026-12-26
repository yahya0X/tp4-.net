using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories
{
    public class MovieRepository : CatalogRepository<Movie>, IMovieRepository
    {
        public MovieRepository(CatalogDbContext context) : base(context) { }

        public async Task<List<Movie>> GetByGenreAsync(Guid genreId)
            => await Query()
                .Include(m => m.Genre)
                .Where(m => m.GenreId == genreId)
                .ToListAsync();

        public async Task<List<Movie>> GetAvailableAsync()
            => await Query()
                .Include(m => m.Genre)
                .Where(m => m.IsAvailable)
                .ToListAsync();
    }
}
