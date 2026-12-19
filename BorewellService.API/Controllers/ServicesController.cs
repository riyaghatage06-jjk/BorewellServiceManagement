
using BorewellService.DAL.Data;
using BorewellService.Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BorewellService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ServicesController : ControllerBase
    {
        private readonly BorewellDbContext _context;

        public ServicesController(BorewellDbContext context)
        {
            _context = context;
        }

        // GET: api/services
        // Public: customers can view active services.
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<Service>>> GetServices()
        {
            var services = await _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.ServiceName)
                .ToListAsync();

            return Ok(services);
        }

        // GET: api/services/1
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<Service>> GetService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.ServiceId == id && s.IsActive);

            if (service == null)
            {
                return NotFound(new
                {
                    message = "Service not found."
                });
            }

            return Ok(service);
        }

        // POST: api/services
        // Admin only.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Service>> CreateService(Service service)
        {
            if (string.IsNullOrWhiteSpace(service.ServiceName))
            {
                return BadRequest(new
                {
                    message = "Service name is required."
                });
            }

            if (service.BasePrice < 0 || service.PricePerFoot < 0)
            {
                return BadRequest(new
                {
                    message = "Service prices cannot be negative."
                });
            }

            service.ServiceId = 0;
            service.ServiceName = service.ServiceName.Trim();
            service.CreatedAt = DateTime.UtcNow;
            service.IsActive = true;

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetService),
                new { id = service.ServiceId },
                service);
        }

        // PUT: api/services/1
        // Admin only.
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateService(
            int id,
            Service service)
        {
            if (id != service.ServiceId)
            {
                return BadRequest(new
                {
                    message = "Service ID does not match."
                });
            }

            if (string.IsNullOrWhiteSpace(service.ServiceName))
            {
                return BadRequest(new
                {
                    message = "Service name is required."
                });
            }

            if (service.BasePrice < 0 || service.PricePerFoot < 0)
            {
                return BadRequest(new
                {
                    message = "Service prices cannot be negative."
                });
            }

            var existingService = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id);

            if (existingService == null)
            {
                return NotFound(new
                {
                    message = "Service not found."
                });
            }

            existingService.ServiceName = service.ServiceName.Trim();
            existingService.Description = service.Description;
            existingService.BasePrice = service.BasePrice;
            existingService.PricePerFoot = service.PricePerFoot;
            existingService.IsActive = service.IsActive;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/services/1
        // Admin only. Deactivates instead of deleting.
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id);

            if (service == null)
            {
                return NotFound(new
                {
                    message = "Service not found."
                });
            }

            service.IsActive = false;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
