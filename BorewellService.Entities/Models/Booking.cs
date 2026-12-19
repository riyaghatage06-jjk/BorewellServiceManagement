
namespace BorewellService.Entities.Models
{
    public class Booking
    {
        public int BookingId { get; set; }
        public int CustomerId { get; set; }
        public int? TechnicianId { get; set; }
        public int ServiceId { get; set; }
        public int? LocationId { get; set; }

        // New Borewell Booking Details
        public string PurposeOfBorewell { get; set; } = string.Empty;
        public string DrillingTechnique { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;

        public DateTime BookingDate { get; set; }
        public string Status { get; set; } = "Requested";
        public string Description { get; set; } = string.Empty;

        public decimal EstimatedAmount { get; set; }
        public decimal ActualDepth { get; set; }
        public decimal TravelDistanceKm { get; set; }
        public decimal TransportRatePerKm { get; set; }
        public decimal TransportationCharge { get; set; }
        public decimal FinalAmount { get; set; }

        public string PaymentStatus { get; set; } = "Pending";
        public string? RazorpayOrderId { get; set; }
        public string? RazorpayPaymentId { get; set; }

        // Cancellation details
        public string? CancellationReason { get; set; }
        public string? CancelledByRole { get; set; }
        public DateTime? CancelledAt { get; set; }

        public int? LastCancelledByTechnicianId { get; set; }

        // Refund tracking
        public string RefundStatus { get; set; } = "Not Applicable";
        public decimal RefundAmount { get; set; }

        public DateTime CreatedAt { get; set; }

        public Customer? Customer { get; set; }
        public Technician? Technician { get; set; }
        public Service? Service { get; set; }
        public Location? Location { get; set; }

        public SiteVisit? SiteVisit { get; set; }
    }
}
