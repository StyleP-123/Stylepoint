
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
    public class StylistsController : ControllerBase
    {
        private readonly StylePointDbContext _context;

        public StylistsController(StylePointDbContext context)
        {
            _context = context;
        }

        // GET: api/Stylists
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Stylist>>> GetStylists()
        {
            var stylists = await _context.Stylists
                .Where(s => s.IsActive)
                .ToListAsync();

            return Ok(stylists);
        }

        // GET: api/Stylists/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Stylist>> GetStylist(int id)
        {
            var stylist = await _context.Stylists
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (stylist == null)
                return NotFound();

            return Ok(stylist);
        }

        // POST: api/Stylists
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Stylist>> CreateStylist(
            CreateStylistDto dto)
        {
            var stylist = new Stylist
            {
                FullName = dto.FullName.Trim(),
                Description = dto.Description?.Trim(),
                ImageUrl = dto.ImageUrl?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Stylists.Add(stylist);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetStylist),
                new { id = stylist.Id },
                stylist
            );
        }

        // PUT: api/Stylists/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStylist(
            int id,
            CreateStylistDto dto)
        {
            var stylist = await _context.Stylists
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (stylist == null)
                return NotFound();

            stylist.FullName = dto.FullName.Trim();
            stylist.Description = dto.Description?.Trim();
            stylist.ImageUrl = dto.ImageUrl?.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Stylists/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteStylist(int id)
        {
            var stylist = await _context.Stylists
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (stylist == null)
                return NotFound();

            stylist.IsActive = false;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
