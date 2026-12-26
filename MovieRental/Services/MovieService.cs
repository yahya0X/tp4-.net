using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class MovieService : IMovieService
    {
        private readonly IMovieRepository _movies;
        private readonly ICatalogUnitOfWork _unitOfWork;

        public MovieService(IMovieRepository movies, ICatalogUnitOfWork unitOfWork)
        {
            _movies = movies;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<Movie>> GetByGenreNameAsync(string genreName)
            => await _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.Genre!.Name == genreName)
                .OrderBy(m => m.Name)
                .ToListAsync();

        public async Task<List<Movie>> GetAllSortedAsync()
            => await _movies.Query()
                .Include(m => m.Genre)
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Genre!.Name)
                .ToListAsync();

        public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId)
            => await _movies.GetByGenreAsync(genreId);

        public async Task<PaginatedList<Movie>> GetAvailableByGenreAsync(Guid genreId, int page, int pageSize)
        {
            page = Math.Max(1, page);
            var total = await _movies.Query().CountAsync(m => m.GenreId == genreId && m.IsAvailable);
            var items = await AvailableByGenre(genreId, page, pageSize).ToListAsync();
            return new PaginatedList<Movie>(items, total, page, pageSize);
        }

        public async Task<List<Movie>> GetAvailableByGenreInMemoryAsync(Guid genreId, int page, int pageSize)
        {
            var allMovies = await _movies.Query().Include(m => m.Genre).ToListAsync();

            return allMovies
                .Where(m => m.GenreId == genreId && m.IsAvailable)
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        public string GetDeferredSql(Guid genreId, int page, int pageSize)
            => AvailableByGenre(genreId, page, pageSize).ToQueryString();

        public string GetImmediateSql()
            => _movies.Query().Include(m => m.Genre).ToQueryString();

        public async Task<List<MovieListItemVm>> GetMovieListAsync()
            => await _movies.Query()
                .OrderBy(m => m.Name)
                .Select(m => new MovieListItemVm
                {
                    Name = m.Name,
                    GenreName = m.Genre!.Name,
                    IsAvailable = m.IsAvailable
                })
                .ToListAsync();

        public async Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
        {
            IQueryable<Movie> query = _movies.Query().Include(m => m.Genre);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim().ToLower();
                query = query.Where(m => m.Name.ToLower().Contains(term));
            }

            if (genreId != null)
                query = query.Where(m => m.GenreId == genreId);

            if (onlyAvailable)
                query = query.Where(m => m.IsAvailable);

            return await query.OrderBy(m => m.Name).ToListAsync();
        }

        public async Task<Movie?> GetByIdAsync(int id)
            => await _movies.Query()
                .Include(m => m.Genre)
                .FirstOrDefaultAsync(m => m.Id == id);

        public async Task CreateAsync(Movie movie)
        {
            await _movies.AddAsync(movie);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> UpdateAsync(Movie movie)
        {
            var existing = await _movies.GetByIdAsync(movie.Id);
            if (existing == null)
                return false;

            existing.Name = movie.Name;
            existing.ImageUrl = movie.ImageUrl;
            existing.GenreId = movie.GenreId;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task DeleteAsync(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie == null)
                return;

            _movies.Remove(movie);
            await _unitOfWork.SaveChangesAsync();
        }

        private IQueryable<Movie> AvailableByGenre(Guid genreId, int page, int pageSize)
            => _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.GenreId == genreId && m.IsAvailable)
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize);
    }
}
