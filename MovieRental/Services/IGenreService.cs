using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IGenreService
    {
        Task<List<Genre>> GetAllAsync();
        Task<Genre?> GetByIdAsync(Guid id);
        Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
        Task<bool> CanDeleteGenreAsync(Guid genreId);
        Task CreateAsync(Genre genre);
        Task<bool> UpdateAsync(Genre genre);
        Task<bool> DeleteAsync(Guid id);
    }
}
