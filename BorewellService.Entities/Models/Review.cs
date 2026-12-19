namespace BorewellService.Entities.Models
{
    public class Review
    {
        public int ReviewId { get; set; }
        public int BookingId { get; set; }
        public int CustomerId { get; set; }
        public int TechnicianId { get; set; }

        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public Booking? Booking { get; set; }
        public Customer? Customer { get; set; }
        public Technician? Technician { get; set; }
    }
}