namespace StylePoint.Backend.Models
{
    public class Booking
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public int StylistId { get; set; }
        public Stylist? Stylist { get; set; }

        public int ServiceId { get; set; }
        public Service? Service { get; set; }

        public DateTime BookingDate { get; set; }

        public string Status { get; set; } = "Pending";

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}