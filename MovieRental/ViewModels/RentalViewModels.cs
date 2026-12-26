namespace MovieRental.ViewModels
{
    public record RentalResult(bool Success, string Message);

    public class RentalHistoryVm
    {
        public int RentalId { get; set; }
        public string MovieTitle { get; set; } = "";
        public DateTime RentedAt { get; set; }
    }

    public class MostRentedMovieVm
    {
        public string MovieTitle { get; set; } = "";
        public int RentalCount { get; set; }
    }
}
