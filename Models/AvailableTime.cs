
namespace StylePoint.Backend.Models
{
    public class AvailableTime
    {
        public int Id { get; set; }

        public int StylistId { get; set; }
        public Stylist? Stylist { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public bool IsAvailable { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
