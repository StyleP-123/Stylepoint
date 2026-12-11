namespace StylePoint.Backend.Models
{
    public class Stylist
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
