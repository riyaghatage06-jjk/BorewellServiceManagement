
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
    public class ReviewsController : ControllerBase
    {
        private readonly BorewellDbContext _context;

        public ReviewsController(BorewellDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReviews()
        {
            var reviews = await _context.Reviews
                .Include(r => r.Customer)
                    .ThenInclude(c => c.User)
                .Include(r => r.Technician)
                    .ThenInclude(t => t.User)
                .Include(r => r.Booking)
                    .ThenInclude(b => b.Service)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return Ok(reviews);
        }

        [HttpGet("technician/{technicianId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTechnicianReviews(int technicianId)
        {
            var technicianExists = await _context.Technicians
                .AnyAsync(t => t.TechnicianId == technicianId);

            if (!technicianExists)
                return NotFound(new { message = "Technician not found." });

            var reviews = await _context.Reviews
                .Include(r => r.Customer)
                    .ThenInclude(c => c.User)
                .Where(r => r.TechnicianId == technicianId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.ReviewId,
                    r.TechnicianId,
                    r.Rating,
                    r.Comment,
                    r.CreatedAt,
                    CustomerName = r.Customer.User.FullName
                })
                .ToListAsync();

            return Ok(reviews);
        }

        [HttpGet("booking/{bookingId}")]
        public async Task<IActionResult> GetBookingReview(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.Technician)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null ||
                !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            var isAdmin = User.IsInRole("Admin");

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == userId);

            var isBookingCustomer =
                customer != null &&
                customer.CustomerId == booking.CustomerId;

            var isAssignedTechnician =
                booking.Technician != null &&
                booking.Technician.UserId == userId;

            if (!isAdmin && !isBookingCustomer && !isAssignedTechnician)
                return Forbid();

            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.BookingId == bookingId);

            return Ok(new
            {
                exists = review != null,
                review = review == null ? null : new
                {
                    review.ReviewId,
                    review.BookingId,
                    review.CustomerId,
                    review.TechnicianId,
                    review.Rating,
                    review.Comment,
                    review.CreatedAt
                }
            });
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CreateReview(
            [FromBody] CreateReviewRequest request)
        {
            if (request == null)
                return BadRequest(new
                {
                    message = "Review details are required."
                });

            if (request.BookingId <= 0)
                return BadRequest(new
                {
                    message = "A valid booking ID is required."
                });

            if (request.Rating < 1 || request.Rating > 5)
                return BadRequest(new
                {
                    message = "Rating must be between 1 and 5."
                });

            if (string.IsNullOrWhiteSpace(request.Comment))
                return BadRequest(new
                {
                    message = "Please enter a review comment."
                });

            if (request.Comment.Trim().Length > 1000)
                return BadRequest(new
                {
                    message = "Review comment cannot exceed 1000 characters."
                });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null ||
                !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized(new
                {
                    message = "User identity could not be determined."
                });

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (customer == null)
                return BadRequest(new
                {
                    message = "Customer profile not found."
                });

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == request.BookingId);

            if (booking == null)
                return NotFound(new
                {
                    message = "Booking not found."
                });

            if (booking.CustomerId != customer.CustomerId)
                return Forbid();

            if (booking.Status != "Completed" &&
                booking.Status != "Payment" &&
                booking.Status != "Closed")
                return BadRequest(new
                {
                    message = "You can review a technician only after the booking is completed."
                });

            if (booking.TechnicianId == null)
                return BadRequest(new
                {
                    message = "No technician is assigned to this booking."
                });

            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t =>
                    t.TechnicianId == booking.TechnicianId.Value);

            if (technician == null)
                return BadRequest(new
                {
                    message = "Assigned technician was not found."
                });

            var existingReview = await _context.Reviews
                .AnyAsync(r => r.BookingId == booking.BookingId);

            if (existingReview)
                return Conflict(new
                {
                    message = "You have already reviewed this booking."
                });

            var review = new Review
            {
                BookingId = booking.BookingId,
                CustomerId = customer.CustomerId,
                TechnicianId = technician.TechnicianId,
                Rating = request.Rating,
                Comment = request.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);

            var previousReviews = await _context.Reviews
                .Where(r => r.TechnicianId == technician.TechnicianId)
                .ToListAsync();

            var totalRating =
                previousReviews.Sum(r => r.Rating) + request.Rating;

            var totalReviews = previousReviews.Count + 1;

            technician.Rating = Math.Round(
                (decimal)totalRating / totalReviews, 2);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Review submitted successfully.",
                reviewId = review.ReviewId,
                bookingId = review.BookingId,
                technicianId = review.TechnicianId,
                rating = review.Rating,
                comment = review.Comment,
                technicianRating = technician.Rating
            });
        }
    }

    public class CreateReviewRequest
    {
        public int BookingId { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
    }
}
