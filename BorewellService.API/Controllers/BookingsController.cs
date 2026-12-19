
using BorewellService.API.DTOs;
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
    public class BookingsController : ControllerBase
    {
        private readonly BorewellDbContext _context;
        private const decimal TransportRatePerKm = 20m;

        public BookingsController(BorewellDbContext context)
        {
            _context = context;
        }

        private int? CurrentUserId
        {
            get
            {
                var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                return int.TryParse(claim, out var userId)
                    ? userId
                    : null;
            }
        }

        private bool IsAdmin()
        {
            return User.IsInRole("Admin");
        }

        private async Task<Customer?> GetCurrentCustomerAsync()
        {
            if (CurrentUserId == null)
                return null;

            return await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == CurrentUserId.Value);
        }

        private async Task<Technician?> GetCurrentTechnicianAsync()
        {
            if (CurrentUserId == null)
                return null;

            return await _context.Technicians
                .FirstOrDefaultAsync(t => t.UserId == CurrentUserId.Value);
        }

        private async Task<bool> CanAccessBookingAsync(Booking booking)
        {
            if (IsAdmin())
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

        private static BookingResponseDto MapBooking(
            Booking booking,
            bool includeCustomerDetails,
            bool includeTechnicianDetails,
            bool includeLocation)
        {
            return new BookingResponseDto
            {
                BookingId = booking.BookingId,
                CustomerId = booking.CustomerId,
                TechnicianId = booking.TechnicianId,
                ServiceId = booking.ServiceId,
                LocationId = booking.LocationId,

                // New borewell details
                PurposeOfBorewell = booking.PurposeOfBorewell,
                DrillingTechnique = booking.DrillingTechnique,
                PropertyType = booking.PropertyType,

                BookingDate = booking.BookingDate,
                Status = booking.Status,
                Description = booking.Description,

                EstimatedAmount = booking.EstimatedAmount,
                ActualDepth = booking.ActualDepth,
                TravelDistanceKm = booking.TravelDistanceKm,
                TransportRatePerKm = booking.TransportRatePerKm,
                TransportationCharge = booking.TransportationCharge,
                FinalAmount = booking.FinalAmount,

                PaymentStatus = booking.PaymentStatus,
                CreatedAt = booking.CreatedAt,

                Customer = includeCustomerDetails && booking.Customer != null
                    ? new CustomerSummaryDto
                    {
                        CustomerId = booking.Customer.CustomerId,
                        Address = booking.Customer.Address,
                        City = booking.Customer.City,
                        State = booking.Customer.State,
                        Pincode = booking.Customer.Pincode,

                        User = booking.Customer.User == null ? null : new UserSummaryDto
                        {
                            FullName = booking.Customer.User.FullName,
                            Email = booking.Customer.User.Email,
                            PhoneNumber = booking.Customer.User.PhoneNumber
                        }
                    }
                    : null,

                Technician = includeTechnicianDetails && booking.Technician != null
                    ? new TechnicianSummaryDto
                    {
                        TechnicianId = booking.Technician.TechnicianId,
                        BusinessName = booking.Technician.BusinessName,
                        Skills = booking.Technician.Skills,
                        ServiceArea = booking.Technician.ServiceArea,
                        Rating = booking.Technician.Rating,

                        User = booking.Technician.User == null ? null : new UserSummaryDto
                        {
                            FullName = booking.Technician.User.FullName,
                            Email = booking.Technician.User.Email,
                            PhoneNumber = booking.Technician.User.PhoneNumber
                        }
                    }
                    : null,

                Service = booking.Service == null ? null : new ServiceSummaryDto
                {
                    ServiceId = booking.Service.ServiceId,
                    ServiceName = booking.Service.ServiceName,
                    Description = booking.Service.Description,
                    BasePrice = booking.Service.BasePrice,
                    PricePerFoot = booking.Service.PricePerFoot
                },

                Location = includeLocation && booking.Location != null
                    ? new LocationSummaryDto
                    {
                        LocationId = booking.Location.LocationId,
                        Address = booking.Location.Address,
                        City = booking.Location.City,
                        State = booking.Location.State,
                        Pincode = booking.Location.Pincode,
                        Latitude = booking.Location.Latitude,
                        Longitude = booking.Location.Longitude
                    }
                    : null
            };
        }

        // ADMIN: Get all bookings.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetBookings()
        {
            if (!IsAdmin())
                return Forbid();

            var bookings = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c!.User)
                .Include(b => b.Technician)
                    .ThenInclude(t => t!.User)
                .Include(b => b.Service)
                .Include(b => b.Location)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var result = bookings.Select(b =>
                MapBooking(b, true, true, true)).ToList();

            return Ok(result);
        }

        // ADMIN, BOOKING CUSTOMER OR ASSIGNED TECHNICIAN.
        [HttpGet("{id}")]
        public async Task<ActionResult<BookingResponseDto>> GetBooking(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c!.User)
                .Include(b => b.Technician)
                    .ThenInclude(t => t!.User)
                .Include(b => b.Service)
                .Include(b => b.Location)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (!await CanAccessBookingAsync(booking))
                return Forbid();

            return Ok(MapBooking(booking, true, true, true));
        }

        // ADMIN OR CUSTOMER: Get customer bookings.
        [HttpGet("customer/{customerId}")]
        public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetCustomerBookings(
            int customerId)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == customerId);

            if (customer == null)
                return NotFound(new { message = "Customer not found." });

            if (!IsAdmin() &&
                (!User.IsInRole("Customer") ||
                 customer.UserId != CurrentUserId))
                return Forbid();

            var bookings = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c!.User)
                .Include(b => b.Service)
                .Include(b => b.Technician)
                    .ThenInclude(t => t!.User)
                .Include(b => b.Location)
                .Where(b => b.CustomerId == customerId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var result = bookings.Select(b =>
                MapBooking(b, true, true, true)).ToList();

            return Ok(result);
        }

        // ADMIN OR TECHNICIAN: Get technician bookings.
        [HttpGet("technician/{technicianId}")]
        public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetTechnicianBookings(
            int technicianId)
        {
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t => t.TechnicianId == technicianId);

            if (technician == null)
                return NotFound(new { message = "Technician not found." });

            if (!IsAdmin() &&
                (!User.IsInRole("Technician") ||
                 technician.UserId != CurrentUserId))
                return Forbid();

            var bookings = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c!.User)
                .Include(b => b.Technician)
                    .ThenInclude(t => t!.User)
                .Include(b => b.Service)
                .Include(b => b.Location)
                .Where(b => b.TechnicianId == technicianId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var result = bookings.Select(b =>
                MapBooking(b, true, true, true)).ToList();

            return Ok(result);
        }

        // CUSTOMER: Create booking.
        [HttpPost]
        public async Task<ActionResult<BookingResponseDto>> CreateBooking(Booking booking)
        {
            if (!User.IsInRole("Customer"))
                return Forbid();

            var customer = await GetCurrentCustomerAsync();

            if (customer == null)
                return BadRequest(new { message = "Customer profile not found." });

            // Validate new borewell booking details.
            var validPurposes = new[]
            {
                "Domestic",
                "Agricultural",
                "Industrial"
            };

            var validTechniques = new[]
            {
                "DTH",
                "Rotary",
                "Percussion",
                "Not Sure"
            };

            var validPropertyTypes = new[]
            {
                "Residential",
                "Agricultural Land",
                "Commercial",
                "Industrial"
            };

            if (!validPurposes.Contains(booking.PurposeOfBorewell?.Trim() ?? ""))
            {
                return BadRequest(new
                {
                    message = "Please select a valid purpose of borewell."
                });
            }

            if (!validTechniques.Contains(booking.DrillingTechnique?.Trim() ?? ""))
            {
                return BadRequest(new
                {
                    message = "Please select a valid drilling technique."
                });
            }

            if (!validPropertyTypes.Contains(booking.PropertyType?.Trim() ?? ""))
            {
                return BadRequest(new
                {
                    message = "Please select a valid property type."
                });
            }

            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.ServiceId == booking.ServiceId &&
                    s.IsActive);

            if (service == null)
                return BadRequest(new { message = "The specified service does not exist or is inactive." });

            if (booking.LocationId.HasValue)
            {
                var locationExists = await _context.Locations
                    .AnyAsync(l =>
                        l.LocationId == booking.LocationId.Value &&
                        l.CustomerId == customer.CustomerId);

                if (!locationExists)
                    return BadRequest(new { message = "Invalid location. Please select one of your saved locations." });
            }

            booking.BookingId = 0;
            booking.CustomerId = customer.CustomerId;
            booking.TechnicianId = null;

            booking.PurposeOfBorewell = booking.PurposeOfBorewell.Trim();
            booking.DrillingTechnique = booking.DrillingTechnique.Trim();
            booking.PropertyType = booking.PropertyType.Trim();

            booking.Customer = null;
            booking.Technician = null;
            booking.Service = null;
            booking.Location = null;

            booking.BookingDate = DateTime.UtcNow;
            booking.CreatedAt = DateTime.UtcNow;
            booking.Status = "Requested";

            booking.EstimatedAmount = service.BasePrice;
            booking.ActualDepth = 0;
            booking.TravelDistanceKm = 0;
            booking.TransportRatePerKm = 0;
            booking.TransportationCharge = 0;
            booking.FinalAmount = 0;

            booking.PaymentStatus = "Pending";
            booking.RazorpayOrderId = null;
            booking.RazorpayPaymentId = null;

            booking.CancellationReason = null;
            booking.CancelledByRole = null;
            booking.CancelledAt = null;
            booking.LastCancelledByTechnicianId = null;

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            booking.Service = service;

            var response = MapBooking(booking, false, false, false);

            return CreatedAtAction(
                nameof(GetBooking),
                new { id = booking.BookingId },
                response);
        }

        // TECHNICIAN: Accept booking.
        [HttpPut("{bookingId}/accept")]
        public async Task<IActionResult> AcceptBooking(int bookingId)
        {
            if (!User.IsInRole("Technician"))
                return Forbid();

            var technician = await GetCurrentTechnicianAsync();

            if (technician == null ||
                !technician.IsVerified ||
                !technician.IsAvailable)
                return Forbid();

            var updated = await _context.Bookings
                .Where(b =>
                    b.BookingId == bookingId &&
                    b.TechnicianId == null &&
                    b.Status == "Requested")
                .ExecuteUpdateAsync(update => update
                    .SetProperty(b => b.TechnicianId, (int?)technician.TechnicianId)
                    .SetProperty(b => b.Status, "Assigned")
                    .SetProperty(b => b.LastCancelledByTechnicianId, (int?)null));

            if (updated == 0)
                return Conflict(new { message = "This booking is no longer available. It may already have been accepted." });

            return Ok(new
            {
                message = "Booking accepted successfully.",
                bookingId,
                technicianId = technician.TechnicianId,
                status = "Assigned"
            });
        }

        // ADMIN: Assign technician manually.
        [HttpPut("{bookingId}/assign/{technicianId}")]
        public async Task<IActionResult> AssignTechnician(
            int bookingId,
            int technicianId)
        {
            if (!IsAdmin())
                return Forbid();

            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t =>
                    t.TechnicianId == technicianId &&
                    t.IsVerified);

            if (technician == null)
                return BadRequest(new { message = "Technician does not exist or is not verified." });

            var updated = await _context.Bookings
                .Where(b =>
                    b.BookingId == bookingId &&
                    b.TechnicianId == null &&
                    b.Status == "Requested")
                .ExecuteUpdateAsync(update => update
                    .SetProperty(b => b.TechnicianId, (int?)technicianId)
                    .SetProperty(b => b.Status, "Assigned")
                    .SetProperty(b => b.LastCancelledByTechnicianId, (int?)null));

            if (updated == 0)
                return Conflict(new { message = "Booking not found or it is no longer available for assignment." });

            return Ok(new
            {
                message = "Technician assigned successfully.",
                bookingId,
                technicianId,
                status = "Assigned"
            });
        }

        // ADMIN OR ASSIGNED TECHNICIAN: Update status.
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateBookingStatus(
            int id,
            [FromBody] BookingStatusRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Status))
                return BadRequest(new { message = "Booking status is required." });

            var booking = await _context.Bookings
                .Include(b => b.Service)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            var isAdmin = IsAdmin();

            var isAssignedTechnician =
                User.IsInRole("Technician") &&
                booking.TechnicianId.HasValue &&
                await _context.Technicians.AnyAsync(t =>
                    t.TechnicianId == booking.TechnicianId.Value &&
                    t.UserId == CurrentUserId &&
                    t.IsVerified);

            if (!isAdmin && !isAssignedTechnician)
                return Forbid();

            var newStatus = request.Status.Trim();

            var allowedStatuses = new[]
            {
                "Requested", "Assigned", "Accepted", "On The Way",
                "Work Started", "Completed", "Payment", "Closed"
            };

            if (!allowedStatuses.Contains(newStatus))
                return BadRequest(new { message = "Invalid booking status." });

            if (!isAdmin &&
                !new[]
                {
                    "Accepted", "On The Way", "Work Started", "Completed"
                }.Contains(newStatus))
                return Forbid();

            var validTransitions = new Dictionary<string, string[]>
            {
                ["Requested"] = new[] { "Assigned" },
                ["Assigned"] = new[] { "Accepted" },
                ["Accepted"] = new[] { "On The Way" },
                ["On The Way"] = new[] { "Work Started" },
                ["Work Started"] = new[] { "Completed" },
                ["Completed"] = new[] { "Payment", "Closed" },
                ["Payment"] = new[] { "Closed" },
                ["Closed"] = Array.Empty<string>()
            };

            if (!validTransitions.TryGetValue(booking.Status, out var nextStatuses) ||
                !nextStatuses.Contains(newStatus))
                return BadRequest(new { message = $"Cannot change booking status from {booking.Status} to {newStatus}." });

            if (newStatus == "Completed")
            {
                if (booking.TechnicianId == null)
                    return BadRequest(new { message = "A technician must be assigned before completing the booking." });

                if (booking.Service == null)
                    return BadRequest(new { message = "Service information could not be found." });

                if (request.ActualDepth < 0 || request.TravelDistanceKm < 0)
                    return BadRequest(new { message = "Depth and travel distance cannot be negative." });

                if (booking.Service.PricePerFoot > 0 && request.ActualDepth <= 0)
                    return BadRequest(new { message = "Actual depth is required for this service." });

                booking.ActualDepth = request.ActualDepth;
                booking.TravelDistanceKm = request.TravelDistanceKm;
                booking.TransportRatePerKm = TransportRatePerKm;

                var roundTripDistance = booking.TravelDistanceKm * 2;

                booking.TransportationCharge =
                    roundTripDistance * booking.TransportRatePerKm;

                var depthCharge =
                    booking.Service.PricePerFoot * booking.ActualDepth;

                booking.FinalAmount =
                    booking.Service.BasePrice +
                    depthCharge +
                    booking.TransportationCharge;
            }

            booking.Status = newStatus;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Booking status updated successfully.",
                bookingId = booking.BookingId,
                status = booking.Status,
                serviceName = booking.Service?.ServiceName,
                basePrice = booking.Service?.BasePrice ?? 0,
                pricePerFoot = booking.Service?.PricePerFoot ?? 0,
                actualDepth = booking.ActualDepth,
                depthCharge = (booking.Service?.PricePerFoot ?? 0) * booking.ActualDepth,
                travelDistanceKm = booking.TravelDistanceKm,
                roundTripDistanceKm = booking.TravelDistanceKm * 2,
                transportRatePerKm = booking.TransportRatePerKm,
                transportationCharge = booking.TransportationCharge,
                finalAmount = booking.FinalAmount
            });
        }

        // CUSTOMER, ASSIGNED TECHNICIAN OR ADMIN: Cancel booking.
        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelBooking(
            int id,
            [FromBody] CancellationRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest(new { message = "Cancellation reason is required." });

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            var isAdmin = IsAdmin();

            var isCustomerOwner =
                User.IsInRole("Customer") &&
                await _context.Customers.AnyAsync(c =>
                    c.CustomerId == booking.CustomerId &&
                    c.UserId == CurrentUserId);

            var isAssignedTechnician =
                User.IsInRole("Technician") &&
                booking.TechnicianId.HasValue &&
                await _context.Technicians.AnyAsync(t =>
                    t.TechnicianId == booking.TechnicianId.Value &&
                    t.UserId == CurrentUserId);

            if (!isAdmin && !isCustomerOwner && !isAssignedTechnician)
                return Forbid();

            if (new[] { "Completed", "Closed", "Payment", "Cancelled" }
                .Contains(booking.Status))
                return BadRequest(new { message = "This booking cannot be cancelled." });

            if (booking.Status == "Work Started" && !isAdmin)
                return Forbid();

            booking.CancellationReason = request.Reason.Trim();
            booking.CancelledAt = DateTime.UtcNow;

            booking.CancelledByRole = isAdmin
                ? "Admin"
                : isCustomerOwner ? "Customer" : "Technician";

            booking.RefundAmount = 0;

            booking.RefundStatus =
                string.Equals(
                    booking.PaymentStatus,
                    "Paid",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Pending Review"
                    : "Not Required";

            if (isAssignedTechnician && !isAdmin)
            {
                booking.LastCancelledByTechnicianId =
                    booking.TechnicianId;

                booking.TechnicianId = null;
                booking.Status = "Requested";
            }
            else
            {
                booking.Status = "Cancelled";
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = isAssignedTechnician && !isAdmin
                    ? "Booking released successfully and is available to other technicians."
                    : "Booking cancelled successfully.",

                bookingId = booking.BookingId,
                status = booking.Status,
                technicianId = booking.TechnicianId,
                cancellationReason = booking.CancellationReason,
                cancelledAt = booking.CancelledAt,
                cancelledByRole = booking.CancelledByRole,
                refundAmount = booking.RefundAmount,
                refundStatus = booking.RefundStatus
            });
        }

        // VERIFIED TECHNICIANS: View available requests.
        [HttpGet("available")]
        public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetAvailableBookings()
        {
            if (!User.IsInRole("Technician"))
                return Forbid();

            var technician = await GetCurrentTechnicianAsync();

            if (technician == null ||
                !technician.IsVerified ||
                !technician.IsAvailable)
                return Forbid();

            var bookings = await _context.Bookings
                .Include(b => b.Service)
                .Where(b =>
                    b.TechnicianId == null &&
                    b.Status == "Requested" &&
                    b.LastCancelledByTechnicianId != technician.TechnicianId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var result = bookings.Select(b =>
                MapBooking(b, false, false, false)).ToList();

            return Ok(result);
        }

        public class BookingStatusRequest
        {
            public string Status { get; set; } = string.Empty;
            public decimal ActualDepth { get; set; }
            public decimal TravelDistanceKm { get; set; }
        }

        public class CancellationRequest
        {
            public string Reason { get; set; } = string.Empty;
        }
    }
}
