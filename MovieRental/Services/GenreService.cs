using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class GenreService : IGenreService
    {
        private readonly IGenericRepository<Genre> _genres;
        private readonly IMovieRepository _movies;
        private readonly ICatalogUnitOfWork _unitOfWork;

        public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies, ICatalogUnitOfWork unitOfWork)
        {
            _genres = genres;
            _movies = movies;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<Genre>> GetAllAsync()
            => await _genres.Query().OrderBy(g => g.Name).ToListAsync();

        public async Task<Genre?> GetByIdAsync(Guid id) => await _genres.GetByIdAsync(id);

        public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
            => await _genres.Query()
                .SelectMany(
                    g => g.Movies.DefaultIfEmpty(),
                    (g, m) => new { g.Id, g.Name, MovieId = (int?)m!.Id })
                .GroupBy(x => new { x.Id, x.Name })
                .Select(group => new GenreCountVm
                {
                    GenreName = group.Key.Name,
                    MovieCount = group.Count(x => x.MovieId != null)
                })
                .OrderByDescending(x => x.MovieCount)
                .ThenBy(x => x.GenreName)
                .ToListAsync();

        public async Task<bool> CanDeleteGenreAsync(Guid genreId)
            => !await _movies.Query().AnyAsync(m => m.GenreId == genreId);

        public async Task CreateAsync(Genre genre)
        {
            await _genres.AddAsync(genre);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> UpdateAsync(Genre genre)
        {
            var existing = await _genres.GetByIdAsync(genre.Id);
            if (existing == null)
                return false;

            existing.Name = genre.Name;
            _genres.Update(existing);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var genre = await _genres.GetByIdAsync(id);
            if (genre == null || !await CanDeleteGenreAsync(id))
                return false;

            _genres.Remove(genre);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
