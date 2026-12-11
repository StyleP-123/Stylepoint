
using System.ComponentModel.DataAnnotations;

namespace StylePoint.Backend.DTOs
{
    public class CreateServiceDto
    {
        [Required(ErrorMessage = "A szolgáltatás neve kötelező.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Range(0.01, 1000000)]
        public decimal Price { get; set; }

        [Range(5, 600)]
        public int DurationMinutes { get; set; }
    }
}
