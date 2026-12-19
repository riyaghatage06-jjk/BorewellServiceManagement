
using BorewellService.DAL.Data;
using BorewellService.Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RazorpayClient = Razorpay.Api.RazorpayClient;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace BorewellService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Customer")]
    public class PaymentsController : ControllerBase
    {
        private readonly BorewellDbContext _context;
        private readonly IConfiguration _configuration;

        public PaymentsController(
            BorewellDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private async Task<Booking?> GetCustomerBooking(int bookingId)
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
                return null;

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (customer == null)
                return null;

            return await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.BookingId == bookingId &&
                    b.CustomerId == customer.CustomerId);
        }

        [HttpGet("booking/{bookingId}")]
        public async Task<IActionResult> GetBookingPayment(int bookingId)
        {
            var booking = await GetCustomerBooking(bookingId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.BookingId == bookingId);

            return Ok(new
            {
                exists = payment != null,
                payment
            });
        }

        [HttpPost("create-order")]
        public async Task<IActionResult> CreateOrder(
            [FromBody] CreatePaymentRequest request)
        {
            var booking = await GetCustomerBooking(request.BookingId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (booking.Status != "Completed" &&
                booking.Status != "Payment")
            {
                return BadRequest(new
                {
                    message = "Payment is available after the service is completed."
                });
            }

            if (booking.PaymentStatus == "Paid" ||
                booking.Status == "Closed")
            {
                return BadRequest(new
                {
                    message = "This booking has already been paid."
                });
            }

            if (booking.FinalAmount <= 0)
                return BadRequest(new { message = "Invalid booking amount." });

            var keyId = _configuration["Razorpay:KeyId"];
            var keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrWhiteSpace(keyId) ||
                string.IsNullOrWhiteSpace(keySecret))
            {
                return StatusCode(500, new
                {
                    message = "Razorpay credentials are not configured."
                });
            }

            try
            {
                var amountPaise = decimal.ToInt64(
                    decimal.Round(
                        booking.FinalAmount * 100m,
                        0,
                        MidpointRounding.AwayFromZero));

                var client = new RazorpayClient(keyId, keySecret);

                var options = new Dictionary<string, object>
                {
                    { "amount", amountPaise },
                    { "currency", "INR" },
                    { "receipt", $"booking_{booking.BookingId}_{Guid.NewGuid():N}" }
                };

                var order = client.Order.Create(options);
                var orderId = order["id"].ToString();

                if (string.IsNullOrWhiteSpace(orderId))
                    return StatusCode(502, new { message = "Razorpay did not return an order ID." });

                booking.RazorpayOrderId = orderId;
                booking.PaymentStatus = "Pending";

                var payment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.BookingId == booking.BookingId);

                if (payment == null)
                {
                    payment = new Payment
                    {
                        BookingId = booking.BookingId,
                        Amount = booking.FinalAmount,
                        PaymentMethod = "Razorpay",
                        PaymentStatus = "Pending",
                        TransactionId = orderId,
                        CreatedAt = DateTime.UtcNow,
                        PaymentDate = DateTime.UtcNow
                    };

                    _context.Payments.Add(payment);
                }
                else
                {
                    payment.Amount = booking.FinalAmount;
                    payment.PaymentMethod = "Razorpay";
                    payment.PaymentStatus = "Pending";
                    payment.TransactionId = orderId;
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    keyId,
                    orderId,
                    amount = amountPaise,
                    currency = "INR",
                    bookingId = booking.BookingId,
                    description = "Borewell service payment"
                });
            }
            catch
            {
                return StatusCode(502, new
                {
                    message = "Unable to create a Razorpay order. Check the API logs and Razorpay test configuration."
                });
            }
        }

        [HttpPost("verify")]
        public async Task<IActionResult> VerifyPayment(
            [FromBody] VerifyPaymentRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RazorpayOrderId) ||
                string.IsNullOrWhiteSpace(request.RazorpayPaymentId) ||
                string.IsNullOrWhiteSpace(request.RazorpaySignature))
            {
                return BadRequest(new
                {
                    message = "Razorpay payment details are required."
                });
            }

            var booking = await GetCustomerBooking(request.BookingId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (booking.PaymentStatus == "Paid" ||
                booking.Status == "Closed")
            {
                return BadRequest(new { message = "This booking is already paid." });
            }

            if (booking.RazorpayOrderId != request.RazorpayOrderId)
            {
                return BadRequest(new { message = "Order ID does not match this booking." });
            }

            var keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrWhiteSpace(keySecret))
                return StatusCode(500, new { message = "Razorpay is not configured." });

            var payload = $"{booking.RazorpayOrderId}|{request.RazorpayPaymentId}";

            using var hmac = new HMACSHA256(
                Encoding.UTF8.GetBytes(keySecret));

            var expectedSignature = Convert.ToHexString(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                .ToLowerInvariant();

            var expectedBytes = Encoding.UTF8.GetBytes(expectedSignature);
            var suppliedBytes = Encoding.UTF8.GetBytes(
                request.RazorpaySignature.ToLowerInvariant());

            if (expectedBytes.Length != suppliedBytes.Length ||
                !CryptographicOperations.FixedTimeEquals(
                    expectedBytes, suppliedBytes))
            {
                return BadRequest(new
                {
                    message = "Payment signature verification failed."
                });
            }

            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.BookingId == booking.BookingId);

            if (payment == null ||
                payment.TransactionId != booking.RazorpayOrderId ||
                payment.PaymentStatus != "Pending")
            {
                return BadRequest(new
                {
                    message = "No matching pending payment was found."
                });
            }

            payment.PaymentStatus = "Success";
            payment.TransactionId = request.RazorpayPaymentId;
            payment.PaymentDate = DateTime.UtcNow;

            booking.RazorpayPaymentId = request.RazorpayPaymentId;
            booking.PaymentStatus = "Paid";
            booking.Status = "Closed";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Payment signature verified successfully.",
                bookingId = booking.BookingId,
                amount = payment.Amount,
                paymentStatus = booking.PaymentStatus,
                bookingStatus = booking.Status,
                transactionId = request.RazorpayPaymentId
            });
        }
    }

    public class CreatePaymentRequest
    {
        public int BookingId { get; set; }
    }

    public class VerifyPaymentRequest
    {
        public int BookingId { get; set; }
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
    }
}
