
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
    [Authorize(Roles = "Customer")]
    public class LocationsController : ControllerBase
    {
        private readonly BorewellDbContext _context;

        public LocationsController(BorewellDbContext context)
        {
            _context = context;
        }

        private async Task<Customer?> GetCurrentCustomerAsync()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
                return null;

            return await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == userId);
        }

        // GET: api/Locations
        [HttpGet]
        public async Task<IActionResult> GetMyLocations()
        {
            var customer = await GetCurrentCustomerAsync();

            if (customer == null)
                return NotFound(new
                {
                    message = "Customer profile not found."
                });

            var locations = await _context.Locations
                .Where(l => l.CustomerId == customer.CustomerId)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new
                {
                    l.LocationId,
                    l.CustomerId,
                    l.Address,
                    l.City,
                    l.State,
                    l.Pincode,
                    l.Latitude,
                    l.Longitude,
                    l.CreatedAt
                })
                .ToListAsync();

            return Ok(locations);
        }

        // POST: api/Locations
        [HttpPost]
        public async Task<IActionResult> CreateLocation(
            [FromBody] CreateLocationRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Location data is required."
                });

            var customer = await GetCurrentCustomerAsync();

            if (customer == null)
                return NotFound(new
                {
                    message = "Customer profile not found."
                });

            if (request.Latitude < -90 || request.Latitude > 90 ||
                request.Longitude < -180 || request.Longitude > 180 ||
                (request.Latitude == 0 && request.Longitude == 0))
            {
                return BadRequest(new
                {
                    message = "Please provide valid GPS coordinates."
                });
            }

            var location = new Location
            {
                CustomerId = customer.CustomerId,
                Address = string.IsNullOrWhiteSpace(request.Address)
                    ? "GPS location"
                    : request.Address.Trim(),
                City = string.IsNullOrWhiteSpace(request.City)
                    ? "GPS coordinates"
                    : request.City.Trim(),
                State = string.IsNullOrWhiteSpace(request.State)
                    ? "GPS coordinates"
                    : request.State.Trim(),
                Pincode = request.Pincode?.Trim() ?? string.Empty,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                CreatedAt = DateTime.UtcNow
            };

            _context.Locations.Add(location);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetLocation),
                new { id = location.LocationId },
                new
                {
                    location.LocationId,
                    location.CustomerId,
                    location.Address,
                    location.City,
                    location.State,
                    location.Pincode,
                    location.Latitude,
                    location.Longitude,
                    location.CreatedAt
                });
        }

        // GET: api/Locations/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetLocation(int id)
        {
            var customer = await GetCurrentCustomerAsync();

            if (customer == null)
                return NotFound(new
                {
                    message = "Customer profile not found."
                });

            var location = await _context.Locations
                .Where(l =>
                    l.LocationId == id &&
                    l.CustomerId == customer.CustomerId)
                .Select(l => new
                {
                    l.LocationId,
                    l.CustomerId,
                    l.Address,
                    l.City,
                    l.State,
                    l.Pincode,
                    l.Latitude,
                    l.Longitude,
                    l.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (location == null)
                return NotFound(new
                {
                    message = "Location not found."
                });

            return Ok(location);
        }
    }

    public class CreateLocationRequest
    {
        public string Address { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public string State { get; set; } = string.Empty;

        public string Pincode { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }
    }
}
