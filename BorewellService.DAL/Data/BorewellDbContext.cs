
using System;
using System.Linq;
using BorewellService.Entities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace BorewellService.DAL.Data
{
    public class BorewellDbContext : DbContext
    {
        public BorewellDbContext(DbContextOptions<BorewellDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Technician> Technicians { get; set; }
        public DbSet<Service> Services { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<SiteVisit> SiteVisits { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Service>()
                .Property(s => s.BasePrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Service>()
                .Property(s => s.PricePerFoot)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.EstimatedAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.ActualDepth)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.FinalAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.TravelDistanceKm)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.TransportRatePerKm)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.TransportationCharge)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.RefundAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Technician>()
                .Property(t => t.Rating)
                .HasPrecision(3, 2);

            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Customer>()
                .HasOne(c => c.User)
                .WithOne()
                .HasForeignKey<Customer>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Technician>()
                .HasOne(t => t.User)
                .WithOne()
                .HasForeignKey<Technician>(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Customer)
                .WithMany()
                .HasForeignKey(b => b.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Technician)
                .WithMany()
                .HasForeignKey(b => b.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Service)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Location)
                .WithMany()
                .HasForeignKey(b => b.LocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Location>()
                .HasOne(l => l.Customer)
                .WithMany()
                .HasForeignKey(l => l.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Booking)
                .WithMany()
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Booking)
                .WithMany()
                .HasForeignKey(r => r.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Customer)
                .WithMany()
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Technician)
                .WithMany()
                .HasForeignKey(r => r.TechnicianId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SiteVisit>()
                .HasOne(s => s.Booking)
                .WithOne(b => b.SiteVisit)
                .HasForeignKey<SiteVisit>(s => s.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        public static void SeedData(BorewellDbContext context)
        {
            SeedAdmin(context);
            SeedServices(context);
        }

        private static void SeedAdmin(BorewellDbContext context)
        {
            const string adminEmail = "admin@borewellcare.com";

            var existingAdmin = context.Users
                .FirstOrDefault(u => u.Email == adminEmail);

            if (existingAdmin != null)
            {
                if (existingAdmin.Role != "Admin")
                {
                    existingAdmin.Role = "Admin";
                    context.SaveChanges();
                }

                return;
            }

            var admin = new User
            {
                FullName = "BorewellCare Administrator",
                Email = adminEmail,
                PhoneNumber = "9999999999",
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<User>();

            admin.PasswordHash = passwordHasher.HashPassword(
                admin,
                "Admin@123"
            );

            context.Users.Add(admin);
            context.SaveChanges();
        }

        private static void SeedServices(BorewellDbContext context)
        {
            if (!context.Services.Any())
            {
                context.Services.AddRange(
                    new Service
                    {
                        ServiceName = "Borewell Drilling",
                        Description = "Borewell drilling service",
                        BasePrice = 0,
                        PricePerFoot = 100,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Borewell Cleaning",
                        Description = "Cleaning and maintenance of existing borewell",
                        BasePrice = 3000,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Pump Installation",
                        Description = "Installation of borewell water pump",
                        BasePrice = 5000,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Pump Repair",
                        Description = "Repair and troubleshooting of borewell pump",
                        BasePrice = 1500,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Borewell Inspection",
                        Description = "Inspection and condition checking of borewell",
                        BasePrice = 1000,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Water Level Measurement",
                        Description = "Measurement of underground water level",
                        BasePrice = 500,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Pipe Installation",
                        Description = "Borewell pipe installation service",
                        BasePrice = 2000,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Service
                    {
                        ServiceName = "Borewell Maintenance",
                        Description = "Regular borewell maintenance service",
                        BasePrice = 1500,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    }
                );

                context.SaveChanges();
            }
        }
    }
}
