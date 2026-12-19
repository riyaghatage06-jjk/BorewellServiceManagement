
using System;

namespace BorewellService.API.DTOs
{
    public class BookingResponseDto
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
        public string Status { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public decimal EstimatedAmount { get; set; }
        public decimal ActualDepth { get; set; }
        public decimal TravelDistanceKm { get; set; }
        public decimal TransportRatePerKm { get; set; }
        public decimal TransportationCharge { get; set; }
        public decimal FinalAmount { get; set; }

        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public CustomerSummaryDto? Customer { get; set; }
        public TechnicianSummaryDto? Technician { get; set; }
        public ServiceSummaryDto? Service { get; set; }
        public LocationSummaryDto? Location { get; set; }
    }

    public class CustomerSummaryDto
    {
        public int CustomerId { get; set; }
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Pincode { get; set; } = string.Empty;

        public UserSummaryDto? User { get; set; }
    }

    public class TechnicianSummaryDto
    {
        public int TechnicianId { get; set; }
        public string BusinessName { get; set; } = string.Empty;
        public string Skills { get; set; } = string.Empty;
        public string ServiceArea { get; set; } = string.Empty;
        public decimal Rating { get; set; }

        public UserSummaryDto? User { get; set; }
    }

    public class UserSummaryDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class ServiceSummaryDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public decimal PricePerFoot { get; set; }
    }

    public class LocationSummaryDto
    {
        public int LocationId { get; set; }
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Pincode { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }
}
