using System;
using System.Collections.Generic;
using System.Text;

namespace BorewellService.Entities.Models
{
    public class Technician
    {
        public int TechnicianId { get; set; }

        public int UserId { get; set; }

        public string BusinessName { get; set; } = string.Empty;

        public string Skills { get; set; } = string.Empty;

        public string ServiceArea { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public double ServiceRadiusKm { get; set; }

        public decimal Rating { get; set; }

        public bool IsAvailable { get; set; }

        public bool IsVerified { get; set; }

        public DateTime CreatedAt { get; set; }

        public User? User { get; set; }
    }
}
