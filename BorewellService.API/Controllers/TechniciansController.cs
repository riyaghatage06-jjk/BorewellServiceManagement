using BorewellService.DAL.Data;
using BorewellService.Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BorewellService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TechniciansController : ControllerBase
    {
        private readonly BorewellDbContext _context;

        public TechniciansController(BorewellDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Technician>>> GetTechnicians()
        {
            var technicians = await _context.Technicians
                .Include(t => t.User)
                .OrderByDescending(t => t.Rating)
                .ToListAsync();

            return Ok(technicians);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Technician>> GetTechnician(int id)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianId == id);

            if (technician == null)
                return NotFound(new { message = "Technician not found." });

            return Ok(technician);
        }

        [HttpGet("my-profile")]
        public async Task<ActionResult<Technician>> GetMyProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null ||
                !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized(new { message = "User identity could not be determined." });
            }

            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.UserId == userId);

            if (technician == null)
                return NotFound(new { message = "Technician profile not found." });

            return Ok(technician);
        }

        [HttpGet("available")]
        public async Task<ActionResult<IEnumerable<Technician>>> GetAvailableTechnicians()
        {
            var technicians = await _context.Technicians
                .Include(t => t.User)
                .Where(t => t.IsAvailable && t.IsVerified)
                .OrderByDescending(t => t.Rating)
                .ToListAsync();

            return Ok(technicians);
        }

        [HttpPost]
        public async Task<ActionResult<Technician>> CreateTechnician(Technician technician)
        {
            technician.TechnicianId = 0;
            technician.CreatedAt = DateTime.UtcNow;
            technician.IsVerified = true;

            var userExists = await _context.Users
                .AnyAsync(u => u.UserId == technician.UserId);

            if (!userExists)
            {
                return BadRequest(new { message = "The specified user does not exist." });
            }

            _context.Technicians.Add(technician);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetTechnician),
                new { id = technician.TechnicianId },
                technician
            );
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTechnician(
            int id,
            [FromBody] Technician technician)
        {
            if (id != technician.TechnicianId)
            {
                return BadRequest(new
                {
                    message = "Technician ID does not match."
                });
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null ||
                !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized(new
                {
                    message = "User identity could not be determined."
                });
            }

            var existingTechnician = await _context.Technicians
                .FirstOrDefaultAsync(t => t.TechnicianId == id);

            if (existingTechnician == null)
            {
                return NotFound(new
                {
                    message = "Technician not found."
                });
            }

            if (existingTechnician.UserId != userId &&
                !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            existingTechnician.BusinessName =
                technician.BusinessName?.Trim() ?? "";

            existingTechnician.Skills =
                technician.Skills?.Trim() ?? "";

            existingTechnician.ServiceArea =
                technician.ServiceArea?.Trim() ?? "";

            existingTechnician.Latitude =
                technician.Latitude;

            existingTechnician.Longitude =
                technician.Longitude;

            existingTechnician.ServiceRadiusKm =
                technician.ServiceRadiusKm;

            existingTechnician.IsAvailable =
                technician.IsAvailable;

            if (User.IsInRole("Admin"))
            {
                existingTechnician.IsVerified =
                    technician.IsVerified;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Technician profile updated successfully.",
                technicianId = existingTechnician.TechnicianId
            });
        }
    }
}