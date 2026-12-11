
using System.Data;
using System.Security.Claims;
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
    [Authorize]
    public class BookingsController : ControllerBase
    {
        private readonly StylePointDbContext _context;

        public BookingsController(StylePointDbContext context)
        {
            _context = context;
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out userId);
        }

        private async Task<bool> IsUserActive(int userId)
        {
            return await _context.Users.AnyAsync(
                u => u.Id == userId && u.Role != "Inactive");
        }

        private async Task<bool> HasConflict(
            int stylistId,
            DateTime start,
            DateTime end,
            int? excludedBookingId = null)
        {
            var bookings = await _context.Bookings
                .Where(b =>
                    b.StylistId == stylistId &&
                    b.Status != "Cancelled" &&
                    (!excludedBookingId.HasValue ||
                     b.Id != excludedBookingId.Value))
                .Select(b => new
                {
                    b.BookingDate,
                    Duration = b.Service!.DurationMinutes
                })
                .ToListAsync();

            return bookings.Any(b =>
            {
                var existingEnd =
                    b.BookingDate.AddMinutes(b.Duration);

                return start < existingEnd &&
                       end > b.BookingDate;
            });
        }

        private async Task<bool> IsTimeAvailable(
            int stylistId,
            DateTime start,
            DateTime end)
        {
            return await _context.AvailableTimes.AnyAsync(a =>
                a.StylistId == stylistId &&
                a.IsAvailable &&
                a.StartTime <= start &&
                a.EndTime >= end);
        }

        private async Task<BookingResponseDto?> GetBookingResponse(int id)
        {
            return await _context.Bookings
                .Where(b => b.Id == id)
                .Select(b => new BookingResponseDto
                {
                    Id = b.Id,
                    UserId = b.UserId,
                    UserName = b.User!.FullName,
                    StylistId = b.StylistId,
                    StylistName = b.Stylist!.FullName,
                    ServiceId = b.ServiceId,
                    ServiceName = b.Service!.Name,
                    BookingDate = b.BookingDate,
                    Status = b.Status,
                    Notes = b.Notes,
                    CreatedAt = b.CreatedAt
                })
                .FirstOrDefaultAsync();
        }

        // GET: api/Bookings
        [HttpGet]
        public async Task<IActionResult> GetBookings()
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            if (!await IsUserActive(userId))
                return Unauthorized();

            var query = _context.Bookings.AsQueryable();

            if (!User.IsInRole("Admin"))
                query = query.Where(b => b.UserId == userId);

            var bookings = await query
                .Select(b => new BookingResponseDto
                {
                    Id = b.Id,
                    UserId = b.UserId,
                    UserName = b.User!.FullName,
                    StylistId = b.StylistId,
                    StylistName = b.Stylist!.FullName,
                    ServiceId = b.ServiceId,
                    ServiceName = b.Service!.Name,
                    BookingDate = b.BookingDate,
                    Status = b.Status,
                    Notes = b.Notes,
                    CreatedAt = b.CreatedAt
                })
                .ToListAsync();

            return Ok(bookings);
        }

        // GET: api/Bookings/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBooking(int id)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            if (!await IsUserActive(userId))
                return Unauthorized();

            var booking = await GetBookingResponse(id);

            if (booking == null)
                return NotFound();

            if (!User.IsInRole("Admin") &&
                booking.UserId != userId)
                return Forbid();

            return Ok(booking);
        }

        // POST: api/Bookings
        [HttpPost]
        public async Task<IActionResult> CreateBooking(
            CreateBookingDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            if (!await IsUserActive(userId))
                return Unauthorized();

            if (dto.BookingDate <= DateTime.Now)
                return BadRequest(
                    "A foglalás időpontjának a jövőben kell lennie.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var stylistExists = await _context.Stylists
                .AnyAsync(s =>
                    s.Id == dto.StylistId && s.IsActive);

            if (!stylistExists)
                return BadRequest(
                    "A fodrász nem található vagy nem aktív.");

            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.Id == dto.ServiceId && s.IsActive);

            if (service == null)
                return BadRequest(
                    "A szolgáltatás nem található vagy nem aktív.");

            var bookingEnd = dto.BookingDate.AddMinutes(
                service.DurationMinutes);

            var timeAvailable = await IsTimeAvailable(
                dto.StylistId,
                dto.BookingDate,
                bookingEnd);

            if (!timeAvailable)
                return BadRequest(
                    "A kiválasztott időpont nem érhető el.");

            var hasConflict = await HasConflict(
                dto.StylistId,
                dto.BookingDate,
                bookingEnd);

            if (hasConflict)
                return BadRequest(
                    "A fodrász ebben az időpontban már foglalt.");

            var booking = new Booking
            {
                UserId = userId,
                StylistId = dto.StylistId,
                ServiceId = dto.ServiceId,
                BookingDate = dto.BookingDate,
                Notes = dto.Notes,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(booking);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var response = await GetBookingResponse(booking.Id);

            return CreatedAtAction(
                nameof(GetBooking),
                new { id = booking.Id },
                response);
        }

        // PUT: api/Bookings/5
        // Foglalás módosítása – csak Admin.
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateBooking(
            int id,
            UpdateBookingDto dto)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var booking = await _context.Bookings.FindAsync(id);

            if (booking == null)
                return NotFound();

            if (booking.Status == "Cancelled" ||
                booking.Status == "Completed")
                return BadRequest(
                    "Ez a foglalás már nem módosítható.");

            var stylistExists = await _context.Stylists
                .AnyAsync(s =>
                    s.Id == dto.StylistId && s.IsActive);

            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.Id == dto.ServiceId && s.IsActive);

            if (!stylistExists || service == null)
                return BadRequest(
                    "Érvénytelen fodrász vagy szolgáltatás.");

            if (dto.BookingDate <= DateTime.Now)
                return BadRequest(
                    "A foglalás időpontjának a jövőben kell lennie.");

            var bookingEnd = dto.BookingDate.AddMinutes(
                service.DurationMinutes);

            var timeAvailable = await IsTimeAvailable(
                dto.StylistId,
                dto.BookingDate,
                bookingEnd);

            if (!timeAvailable)
                return BadRequest(
                    "A kiválasztott időpont nem érhető el.");

            var hasConflict = await HasConflict(
                dto.StylistId,
                dto.BookingDate,
                bookingEnd,
                id);

            if (hasConflict)
                return BadRequest(
                    "A fodrász ebben az időpontban már foglalt.");

            var allowedStatuses = new[]
            {
                "Pending",
                "Confirmed",
                "Completed",
                "Cancelled"
            };

            if (!allowedStatuses.Contains(dto.Status))
                return BadRequest(
                    "Érvénytelen foglalási állapot.");

            booking.StylistId = dto.StylistId;
            booking.ServiceId = dto.ServiceId;
            booking.BookingDate = dto.BookingDate;
            booking.Notes = dto.Notes;
            booking.Status = dto.Status;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return NoContent();
        }

        // DELETE: api/Bookings/5
        // Foglalás lemondása.
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteBooking(int id)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            if (!await IsUserActive(userId))
                return Unauthorized();

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound();

            if (!User.IsInRole("Admin") &&
                booking.UserId != userId)
                return Forbid();

            if (booking.Status == "Cancelled")
                return BadRequest(
                    "Ez a foglalás már le van mondva.");

            if (booking.Status == "Completed")
                return BadRequest(
                    "Befejezett foglalás nem mondható le.");

            booking.Status = "Cancelled";

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
