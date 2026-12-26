using System.ComponentModel.DataAnnotations;
using MovieRental.Models;

namespace MovieRental.ViewModels
{
    public class ReviewListVm
    {
        public List<Review> Reviews { get; set; } = new();
        public double? Average { get; set; }
        public string? Error { get; set; }
    }

    public class ReviewInputModel
    {
        public int MovieId { get; set; }

        [Required(ErrorMessage = "Votre nom est obligatoire.")]
        [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères.")]
        [Display(Name = "Nom")]
        public string Author { get; set; } = "";

        [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
        [Display(Name = "Note (1 à 5)")]
        public int Rating { get; set; } = 5;

        [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères.")]
        [Display(Name = "Commentaire")]
        public string? Comment { get; set; }

        [Display(Name = "Étiquettes (séparées par des virgules)")]
        public string? Tags { get; set; }

        [Display(Name = "Contient des spoilers")]
        public bool Spoiler { get; set; }

        [Display(Name = "Langue")]
        public string? Language { get; set; }
    }
}
