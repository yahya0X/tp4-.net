using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models
{
    public class Movie
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du film est obligatoire.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = "";

        [Display(Name = "Image (URL)")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Genre")]
        public Guid GenreId { get; set; }
        public Genre? Genre { get; set; }

        [ConcurrencyCheck]
        [Display(Name = "Disponible")]
        public bool IsAvailable { get; set; } = true;
    }
}
