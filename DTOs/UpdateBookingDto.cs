namespace StylePoint.Backend.DTOs
{
    public class UpdateBookingDto
    {
        public int StylistId { get; set; }
        public int ServiceId { get; set; }
        public DateTime BookingDate { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = "Pending";
    }
}