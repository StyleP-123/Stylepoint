
using System.ComponentModel.DataAnnotations;

namespace StylePoint.Backend.DTOs
{
    public class UpdateUserDto
    {
        [Required(ErrorMessage = "A teljes név megadása kötelező.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Érvénytelen telefonszám.")]
        [StringLength(30)]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
