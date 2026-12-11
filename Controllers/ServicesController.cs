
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
    public class ServicesController : ControllerBase
    {
        private readonly StylePointDbContext _context;

        public ServicesController(StylePointDbContext context)
        {
            _context = context;
        }

        // GET: api/Services
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Service>>> GetServices()
        {
            var services = await _context.Services
                .Where(s => s.IsActive)
                .ToListAsync();

            return Ok(services);
        }

        // GET: api/Services/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Service>> GetService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (service == null)
                return NotFound();

            return Ok(service);
        }

        // POST: api/Services
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Service>> CreateService(
            CreateServiceDto dto)
        {
            var service = new Service
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                Price = dto.Price,
                DurationMinutes = dto.DurationMinutes,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetService),
                new { id = service.Id },
                service
            );
        }

        // PUT: api/Services/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateService(
            int id,
            CreateServiceDto dto)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (service == null)
                return NotFound();

            service.Name = dto.Name.Trim();
            service.Description = dto.Description?.Trim();
            service.Price = dto.Price;
            service.DurationMinutes = dto.DurationMinutes;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Services/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

            if (service == null)
                return NotFound();

            service.IsActive = false;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
