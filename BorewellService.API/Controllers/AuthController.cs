using BorewellService.API.DTOs;
using BorewellService.API.Services;
using BorewellService.DAL.Data;
using BorewellService.Entities.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;


namespace BorewellService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly BorewellDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly PasswordResetService _passwordResetService;
        private readonly EmailService _emailService;

        public AuthController(
    BorewellDbContext context,
    IConfiguration configuration,
    PasswordResetService passwordResetService,
    EmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _passwordHasher = new PasswordHasher<User>();
            _passwordResetService = passwordResetService;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(
    BorewellService.API.DTOs.RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    message = "Full name, email and password are required."
                });
            }

            var email = request.Email.Trim().ToLower();

            var existingUser = _context.Users
                .FirstOrDefault(u => u.Email.ToLower() == email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    message = "A user with this email already exists."
                });
            }

            var allowedRoles = new[]
            {
                "Customer",
                "Technician"
            };

            var role = string.IsNullOrWhiteSpace(request.Role)
                ? "Customer"
                : request.Role.Trim();

            if (!allowedRoles.Contains(role))
            {
                return BadRequest(new
                {
                    message = "Invalid role. Use Customer or Technician."
                });
            }

            var user = new User
            {
                UserId = 0,
                FullName = request.FullName.Trim(),
                Email = email,
                PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty,
                Role = role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            // Create Customer profile
            if (role == "Customer")
            {
                var customer = new Customer
                {
                    CustomerId = 0,
                    UserId = user.UserId,
                    Address = string.Empty,
                    City = string.Empty,
                    State = string.Empty,
                    Pincode = string.Empty,
                    Latitude = 0,
                    Longitude = 0,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Customers.Add(customer);

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Customer registration successful.",
                    userId = user.UserId,
                    customerId = customer.CustomerId,
                    fullName = user.FullName,
                    email = user.Email,
                    role = user.Role
                });
            }

            // Create Technician profile
            if (role == "Technician")
            {
                var technician = new Technician
                {
                    TechnicianId = 0,
                    UserId = user.UserId,
                    BusinessName = string.Empty,
                    Skills = string.Empty,
                    ServiceArea = string.Empty,
                    Latitude = 0,
                    Longitude = 0,
                    ServiceRadiusKm = 10,
                    Rating = 0,
                    IsAvailable = false,
                    IsVerified = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Technicians.Add(technician);

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Technician registration successful. Verification is required.",
                    userId = user.UserId,
                    technicianId = technician.TechnicianId,
                    fullName = user.FullName,
                    email = user.Email,
                    role = user.Role,
                    isVerified = technician.IsVerified
                });
            }

            return BadRequest(new
            {
                message = "Unable to complete registration."
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(
    BorewellService.API.DTOs.LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new
                {
                    message = "Email and password are required."
                });
            }

            var email = request.Email.Trim().ToLower();

            var user = _context.Users
                .FirstOrDefault(u => u.Email.ToLower() == email);

            if (user == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            if (!user.IsActive)
            {
                return Unauthorized(new
                {
                    message = "This account is inactive."
                });
            }

            var passwordResult = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            if (user.Role == "Technician")
            {
                var technician = await _context.Technicians
                    .FirstOrDefaultAsync(t => t.UserId == user.UserId);

                if (technician != null)
                {
                    technician.IsAvailable = true;
                    await _context.SaveChangesAsync();
                }
            }

            var token = GenerateJwtToken(user);

            return Ok(new
            {
                message = "Login successful.",
                token = token,
                userId = user.UserId,
                fullName = user.FullName,
                email = user.Email,
                role = user.Role
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
    BorewellService.API.DTOs.ForgotPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(new { message = "Email is required." });
            }

            var email = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

            // Do not reveal whether an email is registered.
            if (user == null || !user.IsActive)
            {
                return Ok(new
                {
                    message = "If this email is registered, a password reset OTP will be sent."
                });
            }

            var otp = RandomNumberGenerator.GetInt32(100000, 1000000)
                .ToString();

            _passwordResetService.StoreOtp(email, otp);

            try
            {
                await _emailService.SendOtpAsync(email, otp);

                return Ok(new
                {
                    message = "Password reset OTP sent to your registered email."
                });
            }
            catch
            {
                return StatusCode(500, new
                {
                    message = "Unable to send OTP. Please try again later."
                });
            }
        }


        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
    BorewellService.API.DTOs.ResetPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Otp) ||
                string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest(new
                {
                    message = "Email, OTP and new password are required."
                });
            }

            if (request.NewPassword.Length < 8)
            {
                return BadRequest(new
                {
                    message = "Password must contain at least 8 characters."
                });
            }

            var email = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

            if (user == null || !user.IsActive)
            {
                return BadRequest(new
                {
                    message = "Invalid or expired OTP."
                });
            }

            var isValid = _passwordResetService.VerifyOtp(
                email,
                request.Otp.Trim());

            if (!isValid)
            {
                return BadRequest(new
                {
                    message = "Invalid or expired OTP."
                });
            }

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.NewPassword);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Password reset successful. You can now login."
            });
        }
        private string GenerateJwtToken(User user)
        {
            var key = _configuration["JwtSettings:Key"];

            var issuer = _configuration["JwtSettings:Issuer"];

            var audience = _configuration["JwtSettings:Audience"];

            var duration = _configuration
                .GetValue<int>("JwtSettings:DurationInMinutes");

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.FullName),

                new Claim(
                    ClaimTypes.Email,
                    user.Email),

                new Claim(
                    ClaimTypes.Role,
                    user.Role)
            };

            var securityKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(key!));

            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(duration),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }
    }
}