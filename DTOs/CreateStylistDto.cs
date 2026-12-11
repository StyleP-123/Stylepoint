
using System.ComponentModel.DataAnnotations;

namespace StylePoint.Backend.DTOs
{
    public class CreateStylistDto
    {
        [Required(ErrorMessage = "A stylist neve kötelező.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string? ImageUrl { get; set; }
    }
}
