using MovieRental.Models;

namespace MovieRental.ViewModels
{
    public class StatsVm
    {
        public List<Movie> SortedMovies { get; set; } = new();
        public List<MovieListItemVm> MovieList { get; set; } = new();
        public List<GenreCountVm> MovieCountByGenre { get; set; } = new();
        public List<MostRentedMovieVm> MostRented { get; set; } = new();
        public List<Movie> NeverRented { get; set; } = new();
        public double AverageRentalsPerCustomer { get; set; }
        public string DeferredSql { get; set; } = "";
        public string ImmediateSql { get; set; } = "";
    }
}
