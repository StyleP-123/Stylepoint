
namespace StylePoint.Backend.DTOs
{
    public class AvailableTimeResponseDto
    {
        public int Id { get; set; }
        public int StylistId { get; set; }
        public string StylistName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }
}
