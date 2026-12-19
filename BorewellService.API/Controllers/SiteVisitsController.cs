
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
    public class SiteVisitsController : ControllerBase
    {
        private readonly BorewellDbContext _context;

        public SiteVisitsController(BorewellDbContext context)
        {
            _context = context;
        }

        private int? CurrentUserId
        {
            get
            {
                var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(claim, out var id) ? id : null;
            }
        }

        private async Task<bool> CanAccessBooking(Booking booking)
        {
            if (User.IsInRole("Admin"))
                return true;

            if (User.IsInRole("Customer"))
            {
                return await _context.Customers.AnyAsync(c =>
                    c.CustomerId == booking.CustomerId &&
                    c.UserId == CurrentUserId);
            }

            if (User.IsInRole("Technician") &&
                booking.TechnicianId.HasValue)
            {
                return await _context.Technicians.AnyAsync(t =>
                    t.TechnicianId == booking.TechnicianId.Value &&
                    t.UserId == CurrentUserId);
            }

            return false;
        }

        // CUSTOMER, ASSIGNED TECHNICIAN OR ADMIN: View Site Visit.
        [HttpGet("booking/{bookingId}")]
        public async Task<IActionResult> GetSiteVisit(int bookingId)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (!await CanAccessBooking(booking))
                return Forbid();

            var visit = await _context.SiteVisits
                .AsNoTracking()
                .Where(s => s.BookingId == bookingId)
                .Select(s => new
                {
                    s.SiteVisitId,
                    s.BookingId,
                    s.ScheduledDate,
                    s.ArrivedAt,
                    s.CompletedAt,
                    s.Status,
                    s.Findings,
                    s.Recommendations,
                    s.Notes,
                    s.PhotoUrls,
                    s.CreatedAt,
                    s.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (visit == null)
                return NotFound(new
                {
                    message = "Site visit has not been created yet."
                });

            return Ok(visit);
        }

        // ASSIGNED VERIFIED TECHNICIAN OR ADMIN: Create/Update Site Visit.
        [HttpPut("booking/{bookingId}")]
        public async Task<IActionResult> SaveSiteVisit(
            int bookingId,
            [FromBody] SiteVisitRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Invalid site visit details."
                });

            var booking = await _context.Bookings
                .Include(b => b.SiteVisit)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            var isAdmin = User.IsInRole("Admin");

            var isAssignedTechnician =
                User.IsInRole("Technician") &&
                booking.TechnicianId.HasValue &&
                await _context.Technicians.AnyAsync(t =>
                    t.TechnicianId == booking.TechnicianId.Value &&
                    t.UserId == CurrentUserId &&
                    t.IsVerified);

            if (!isAdmin && !isAssignedTechnician)
                return Forbid();

            var status = request.Status?.Trim();

            if (string.IsNullOrWhiteSpace(status) ||
                !new[] { "Scheduled", "Arrived", "Completed" }
                    .Contains(status))
            {
                return BadRequest(new
                {
                    message = "Status must be Scheduled, Arrived or Completed."
                });
            }

            if (request.ScheduledDate.HasValue &&
                request.ScheduledDate.Value < DateTime.UtcNow.AddMinutes(-5))
            {
                return BadRequest(new
                {
                    message = "Scheduled date cannot be in the past."
                });
            }

            var visit = booking.SiteVisit;

            // A completed Site Visit cannot be modified again.
            if (visit != null && visit.Status == "Completed")
            {
                return BadRequest(new
                {
                    message = "This site visit is already completed and cannot be modified."
                });
            }

            // Findings are mandatory before completing the visit.
            if (status == "Completed" &&
                string.IsNullOrWhiteSpace(request.Findings))
            {
                return BadRequest(new
                {
                    message = "Please enter site visit findings before completing the visit."
                });
            }

            if (visit == null)
            {
                visit = new SiteVisit
                {
                    BookingId = bookingId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.SiteVisits.Add(visit);
            }

            visit.Status = status;
            visit.ScheduledDate = request.ScheduledDate;
            visit.Findings = request.Findings?.Trim() ?? string.Empty;
            visit.Recommendations = request.Recommendations?.Trim() ?? string.Empty;
            visit.Notes = request.Notes?.Trim() ?? string.Empty;
            visit.PhotoUrls = request.PhotoUrls?.Trim();

            if (status == "Arrived" && visit.ArrivedAt == null)
            {
                visit.ArrivedAt = DateTime.UtcNow;
            }

            if (status == "Completed")
            {
                if (visit.ArrivedAt == null)
                    visit.ArrivedAt = DateTime.UtcNow;

                visit.CompletedAt = DateTime.UtcNow;
            }

            visit.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Site visit saved successfully.",
                siteVisitId = visit.SiteVisitId,
                bookingId = visit.BookingId,
                status = visit.Status,
                scheduledDate = visit.ScheduledDate,
                arrivedAt = visit.ArrivedAt,
                completedAt = visit.CompletedAt
            });
        }
    }

    public class SiteVisitRequest
    {
        public DateTime? ScheduledDate { get; set; }
        public string Status { get; set; } = "Scheduled";
        public string Findings { get; set; } = string.Empty;
        public string Recommendations { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string? PhotoUrls { get; set; }
    }
}
