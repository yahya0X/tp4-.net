using MovieRental.Models;

namespace MovieRental.ViewModels
{
    public class MovieListItemVm
    {
        public string Name { get; set; } = "";
        public string GenreName { get; set; } = "";
        public bool IsAvailable { get; set; }
    }

    public class GenreCountVm
    {
        public string GenreName { get; set; } = "";
        public int MovieCount { get; set; }
    }

    public class GenreDetailsVm
    {
        public Genre Genre { get; set; } = new();
        public List<Movie> Movies { get; set; } = new();
    }

    public class MovieDetailsVm
    {
        public Movie Movie { get; set; } = new();
        public ReviewListVm Reviews { get; set; } = new();
        public ReviewInputModel NewReview { get; set; } = new();
    }
}
