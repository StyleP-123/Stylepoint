
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StylePoint.Backend.Data;
using StylePoint.Backend.DTOs;
using StylePoint.Backend.Models;

namespace StylePoint.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AvailableTimesController : ControllerBase
    {
        private readonly StylePointDbContext _context;

        public AvailableTimesController(StylePointDbContext context)
        {
            _context = context;
        }

        // GET: api/AvailableTimes?stylistId=1&date=2026-12-15
        [HttpGet]
        public async Task<IActionResult> GetAvailableTimes(
            int stylistId,
            DateTime date)
        {
            if (stylistId <= 0)
                return BadRequest("Érvénytelen fodrászazonosító.");

            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            var stylistExists = await _context.Stylists
                .AnyAsync(s => s.Id == stylistId && s.IsActive);

            if (!stylistExists)
                return NotFound("A fodrász nem található.");

            var slots = await _context.AvailableTimes
                .Where(a =>
                    a.StylistId == stylistId &&
                    a.IsAvailable &&
                    a.StartTime >= dayStart &&
                    a.StartTime < dayEnd)
                .Select(a => new AvailableTimeResponseDto
                {
                    Id = a.Id,
                    StylistId = a.StylistId,
                    StylistName = a.Stylist!.FullName,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime
                })
                .ToListAsync();

            var bookings = await _context.Bookings
                .Where(b =>
                    b.StylistId == stylistId &&
                    b.Status != "Cancelled" &&
                    b.BookingDate < dayEnd &&
                    b.BookingDate >= dayStart.AddHours(-12))
                .Select(b => new
                {
                    b.BookingDate,
                    Duration = b.Service!.DurationMinutes
                })
                .ToListAsync();

            var freeSlots = slots.Where(slot =>
                !bookings.Any(booking =>
                {
                    var bookingEnd = booking.BookingDate
                        .AddMinutes(booking.Duration);

                    return slot.StartTime < bookingEnd &&
                           slot.EndTime > booking.BookingDate;
                }))
                .OrderBy(slot => slot.StartTime)
                .ToList();

            return Ok(freeSlots);
        }

        // POST: api/AvailableTimes
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateAvailableTime(
            CreateAvailableTimeDto dto)
        {
            if (dto.StartTime <= DateTime.Now)
                return BadRequest("Csak jövőbeli időpont rögzíthető.");

            if (dto.EndTime <= dto.StartTime)
                return BadRequest("A befejezésnek a kezdés után kell lennie.");

            if (dto.StartTime.Date != dto.EndTime.Date)
                return BadRequest("Az időpont nem nyúlhat át másik napra.");

            var stylistExists = await _context.Stylists
                .AnyAsync(s => s.Id == dto.StylistId && s.IsActive);

            if (!stylistExists)
                return BadRequest("A fodrász nem található vagy nem aktív.");

            var overlaps = await _context.AvailableTimes.AnyAsync(a =>
                a.StylistId == dto.StylistId &&
                a.IsAvailable &&
                dto.StartTime < a.EndTime &&
                dto.EndTime > a.StartTime);

            if (overlaps)
                return BadRequest("Ez az időszak már szerepel a beosztásban.");

            var availableTime = new AvailableTime
            {
                StylistId = dto.StylistId,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.AvailableTimes.Add(availableTime);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "A szabad időpont sikeresen létrejött.",
                availableTime.Id,
                availableTime.StylistId,
                availableTime.StartTime,
                availableTime.EndTime
            });
        }

        // DELETE: api/AvailableTimes/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteAvailableTime(int id)
        {
            var availableTime = await _context.AvailableTimes
                .FindAsync(id);

            if (availableTime == null)
                return NotFound();

            availableTime.IsAvailable = false;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
