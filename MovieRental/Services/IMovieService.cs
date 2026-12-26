using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IMovieService
    {
        Task<List<Movie>> GetByGenreNameAsync(string genreName);
        Task<List<Movie>> GetAllSortedAsync();
        Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
        Task<PaginatedList<Movie>> GetAvailableByGenreAsync(Guid genreId, int page, int pageSize);
        Task<List<Movie>> GetAvailableByGenreInMemoryAsync(Guid genreId, int page, int pageSize);
        string GetDeferredSql(Guid genreId, int page, int pageSize);
        string GetImmediateSql();
        Task<List<MovieListItemVm>> GetMovieListAsync();
        Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);

        Task<Movie?> GetByIdAsync(int id);
        Task CreateAsync(Movie movie);
        Task<bool> UpdateAsync(Movie movie);
        Task DeleteAsync(int id);
    }
}
