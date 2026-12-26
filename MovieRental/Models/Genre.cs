using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models
{
    public class Genre
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Le nom du genre est obligatoire.")]
        [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = "";

        public ICollection<Movie> Movies { get; set; } = new List<Movie>();
    }
}
