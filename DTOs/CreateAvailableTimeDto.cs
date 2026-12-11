
using System.ComponentModel.DataAnnotations;

namespace StylePoint.Backend.DTOs
{
    public class CreateAvailableTimeDto
    {
        [Range(1, int.MaxValue)]
        public int StylistId { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }
    }
}
