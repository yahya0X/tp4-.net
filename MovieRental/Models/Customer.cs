using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Required, StringLength(256)]
        public string Name { get; set; } = "";

        [EmailAddress]
        public string? Email { get; set; }

        [StringLength(450)]
        public string? UserId { get; set; }

        public int MembershipTypeId { get; set; }
        public MembershipType? MembershipType { get; set; }

        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
    }
}
