namespace StylePoint.Backend.DTOs
{
    public class CreateBookingDto
    {
        public int StylistId { get; set; }
        public int ServiceId { get; set; }
        public DateTime BookingDate { get; set; }
        public string? Notes { get; set; }
    }
}