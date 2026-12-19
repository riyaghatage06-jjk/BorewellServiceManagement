using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace BorewellService.Entities.Models
{
    public class SiteVisit
    {
        public int SiteVisitId { get; set; }

        public int BookingId { get; set; }

        public DateTime? ScheduledDate { get; set; }

        public DateTime? ArrivedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public string Status { get; set; } = "Scheduled";

        public string Findings { get; set; } = string.Empty;

        public string Recommendations { get; set; } = string.Empty;

        public string Notes { get; set; } = string.Empty;

        public string? PhotoUrls { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public Booking? Booking { get; set; }
    }
}
