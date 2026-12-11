
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StylePoint.Backend.Data;
using StylePoint.Backend.DTOs;
using StylePoint.Backend.Models;
using System.Security.Claims;

namespace StylePoint.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly StylePointDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UsersController(
            StylePointDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // GET: api/Users
        // Csak Admin kérheti le az összes felhasználót.
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.Role,
                    u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        // GET: api/Users/5
        // Saját adat vagy Admin által lekérhető adat.
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var currentUserId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!User.IsInRole("Admin") &&
                currentUserId != id.ToString())
            {
                return Forbid();
            }

            var user = await _context.Users
                .Where(u => u.Id == id && u.Role != "Inactive")
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.Role,
                    u.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound();

            return Ok(user);
        }

        // GET: api/Users/me
        // Bejelentkezett felhasználó saját adatai.
        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var currentUserId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(currentUserId, out int userId))
                return Unauthorized();

            var user = await _context.Users
                .Where(u => u.Id == userId && u.Role != "Inactive")
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.Role,
                    u.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound();

            return Ok(user);
        }

        // PUT: api/Users/5
        // Saját profil módosítása vagy Admin általi módosítás.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateUser(
            int id,
            UpdateUserDto dto)
        {
            var currentUserId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!User.IsInRole("Admin") &&
                currentUserId != id.ToString())
            {
                return Forbid();
            }

            var user = await _context.Users.FindAsync(id);

            if (user == null || user.Role == "Inactive")
                return NotFound();

            user.FullName = dto.FullName.Trim();
            user.PhoneNumber = dto.PhoneNumber.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Users/change-password
        // Bejelentkezett felhasználó jelszócseréje.
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordDto dto)
        {
            var currentUserId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(currentUserId, out int userId))
                return Unauthorized();

            var user = await _context.Users.FindAsync(userId);

            if (user == null || user.Role == "Inactive")
                return NotFound();

            var verificationResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    dto.CurrentPassword
                );

            if (verificationResult == PasswordVerificationResult.Failed)
                return BadRequest(new
                {
                    message = "A jelenlegi jelszó nem megfelelő."
                });

            if (string.IsNullOrWhiteSpace(dto.NewPassword) ||
                dto.NewPassword.Length < 8)
            {
                return BadRequest(new
                {
                    message = "Az új jelszónak legalább 8 karakteresnek kell lennie."
                });
            }

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                dto.NewPassword
            );

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "A jelszó sikeresen megváltozott."
            });
        }

        // DELETE: api/Users/5
        // Felhasználó inaktiválása, csak Admin által.
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null || user.Role == "Inactive")
                return NotFound();

            user.Role = "Inactive";

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
