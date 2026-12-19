
using BorewellService.DAL.Data;
using BorewellService.Entities.Models;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;

namespace BorewellService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly BorewellDbContext _context;
        private readonly IConfiguration _configuration;

        private const string ExcelContentType =
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public AdminController(
            BorewellDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private string GetBackupDirectory()
        {
            var directory = _configuration["BackupSettings:Directory"];

            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException(
                    "Backup directory is not configured.");

            return Path.GetFullPath(directory);
        }

        // DASHBOARD
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var totalUsers = await _context.Users.CountAsync();
            var totalCustomers = await _context.Customers.CountAsync();

            var totalTechnicians = await _context.Technicians
                .CountAsync(t => t.User != null && t.User.IsActive);

            var verifiedTechnicians =
                await _context.Technicians.CountAsync(t =>
                    t.User != null &&
                    t.User.IsActive &&
                    t.IsVerified);

            var pendingTechnicians =
                await _context.Technicians.CountAsync(t =>
                    t.User != null &&
                    t.User.IsActive &&
                    !t.IsVerified);

            var totalServices = await _context.Services.CountAsync();

            var activeServices =
                await _context.Services.CountAsync(s => s.IsActive);

            var totalBookings = await _context.Bookings.CountAsync();

            var requestedBookings =
                await _context.Bookings.CountAsync(b => b.Status == "Requested");

            var activeBookings =
                await _context.Bookings.CountAsync(b =>
                    b.Status == "Assigned" ||
                    b.Status == "Accepted" ||
                    b.Status == "On The Way" ||
                    b.Status == "Work Started");

            var completedBookings =
                await _context.Bookings.CountAsync(b => b.Status == "Completed");

            var cancelledBookings =
                await _context.Bookings.CountAsync(b => b.Status == "Cancelled");

            var totalRevenue =
                await _context.Bookings
                    .Where(b =>
                        b.Status == "Completed" ||
                        b.Status == "Payment" ||
                        b.Status == "Closed")
                    .SumAsync(b => b.FinalAmount);

            return Ok(new
            {
                totalUsers,
                totalCustomers,
                totalTechnicians,
                verifiedTechnicians,
                pendingTechnicians,
                totalServices,
                activeServices,
                totalBookings,
                requestedBookings,
                activeBookings,
                completedBookings,
                cancelledBookings,
                totalRevenue
            });
        }

        // USERS
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.Role,
                    u.IsActive,
                    u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        // CUSTOMERS
        [HttpGet("customers")]
        public async Task<IActionResult> GetCustomers()
        {
            var customers = await _context.Customers
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.CustomerId,
                    c.UserId,
                    FullName = c.User != null ? c.User.FullName : "",
                    Email = c.User != null ? c.User.Email : "",
                    PhoneNumber = c.User != null ? c.User.PhoneNumber : "",
                    c.Address,
                    c.City,
                    c.State,
                    c.Pincode,
                    c.Latitude,
                    c.Longitude,
                    IsActive = c.User != null && c.User.IsActive,
                    c.CreatedAt
                })
                .ToListAsync();

            return Ok(customers);
        }

        // ACTIVE TECHNICIANS
        [HttpGet("technicians")]
        public async Task<IActionResult> GetTechnicians()
        {
            var technicians = await _context.Technicians
                .Include(t => t.User)
                .Where(t => t.User != null && t.User.IsActive)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new
                {
                    t.TechnicianId,
                    t.UserId,
                    FullName = t.User != null ? t.User.FullName : "",
                    Email = t.User != null ? t.User.Email : "",
                    PhoneNumber = t.User != null ? t.User.PhoneNumber : "",
                    t.BusinessName,
                    t.Skills,
                    t.ServiceArea,
                    t.ServiceRadiusKm,
                    t.Rating,
                    t.IsAvailable,
                    t.IsVerified,
                    IsActive = t.User != null && t.User.IsActive,
                    t.CreatedAt
                })
                .ToListAsync();

            return Ok(technicians);
        }

        // BOOKINGS
        [HttpGet("bookings")]
        public async Task<IActionResult> GetBookings()
        {
            var bookings = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c.User)
                .Include(b => b.Technician)
                    .ThenInclude(t => t.User)
                .Include(b => b.Service)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.BookingId,
                    b.CustomerId,
                    CustomerName = b.Customer != null && b.Customer.User != null
                        ? b.Customer.User.FullName : "",
                    b.TechnicianId,
                    TechnicianName = b.Technician != null && b.Technician.User != null
                        ? b.Technician.User.FullName : "Not Assigned",
                    b.ServiceId,
                    ServiceName = b.Service != null
                        ? b.Service.ServiceName : "",
                    b.BookingDate,
                    b.Status,
                    b.PurposeOfBorewell,
                    b.DrillingTechnique,
                    b.PropertyType,
                    b.EstimatedAmount,
                    b.ActualDepth,
                    b.FinalAmount,
                    b.CreatedAt
                })
                .ToListAsync();

            return Ok(bookings);
        }

        // GET SERVICES
        [HttpGet("services")]
        public async Task<IActionResult> GetServices()
        {
            var services = await _context.Services
                .OrderBy(s => s.ServiceName)
                .Select(s => new
                {
                    s.ServiceId,
                    s.ServiceName,
                    s.Description,
                    s.BasePrice,
                    s.PricePerFoot,
                    s.IsActive,
                    s.CreatedAt
                })
                .ToListAsync();

            return Ok(services);
        }

        // ADD SERVICE
        [HttpPost("services")]
        public async Task<IActionResult> AddService(
            [FromBody] ServiceRequest request)
        {
            var serviceName = request.ServiceName.Trim();

            if (await _context.Services.AnyAsync(s =>
                s.ServiceName.ToLower() == serviceName.ToLower()))
            {
                return Conflict(new
                {
                    message = "A service with this name already exists."
                });
            }

            var service = new Service
            {
                ServiceName = serviceName,
                Description = request.Description?.Trim() ?? "",
                BasePrice = request.BasePrice,
                PricePerFoot = request.PricePerFoot,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Service added successfully.",
                service.ServiceId,
                service.ServiceName,
                service.Description,
                service.BasePrice,
                service.PricePerFoot,
                service.IsActive
            });
        }

        // UPDATE SERVICE
        [HttpPut("services/{id}")]
        public async Task<IActionResult> UpdateService(
            int id,
            [FromBody] ServiceRequest request)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id);

            if (service == null)
                return NotFound(new { message = "Service not found." });

            var serviceName = request.ServiceName.Trim();

            var duplicateExists = await _context.Services.AnyAsync(s =>
                s.ServiceId != id &&
                s.ServiceName.ToLower() == serviceName.ToLower());

            if (duplicateExists)
                return Conflict(new
                {
                    message = "Another service already uses this name."
                });

            service.ServiceName = serviceName;
            service.Description = request.Description?.Trim() ?? "";
            service.BasePrice = request.BasePrice;
            service.PricePerFoot = request.PricePerFoot;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Service and pricing updated successfully.",
                service.ServiceId,
                service.ServiceName,
                service.Description,
                service.BasePrice,
                service.PricePerFoot,
                service.IsActive
            });
        }

        // VERIFY TECHNICIAN
        [HttpPut("technicians/{id}/verify")]
        public async Task<IActionResult> VerifyTechnician(int id)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianId == id);

            if (technician == null)
                return NotFound(new { message = "Technician not found." });

            if (technician.User == null || !technician.User.IsActive)
                return BadRequest(new
                {
                    message = "An inactive technician cannot be verified."
                });

            technician.IsVerified = true;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Technician verified successfully.",
                technicianId = technician.TechnicianId,
                isVerified = technician.IsVerified
            });
        }

        // UNVERIFY TECHNICIAN
        [HttpPut("technicians/{id}/unverify")]
        public async Task<IActionResult> UnverifyTechnician(int id)
        {
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t => t.TechnicianId == id);

            if (technician == null)
                return NotFound(new { message = "Technician not found." });

            technician.IsVerified = false;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Technician verification removed.",
                technicianId = technician.TechnicianId,
                isVerified = technician.IsVerified
            });
        }

        // REMOVE TECHNICIAN (SAFE DEACTIVATION)
        [HttpDelete("technicians/{id}")]
        public async Task<IActionResult> DeleteTechnician(int id)
        {
            var technician = await _context.Technicians
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TechnicianId == id);

            if (technician == null)
            {
                return NotFound(new
                {
                    message = "Technician not found."
                });
            }

            if (technician.User == null)
            {
                return Conflict(new
                {
                    message = "The technician account could not be found. No changes were made."
                });
            }

            if (technician.User.Role == "Admin")
            {
                return BadRequest(new
                {
                    message = "An administrator account cannot be removed as a technician."
                });
            }

            if (!technician.User.IsActive)
            {
                return Ok(new
                {
                    message = "This technician has already been removed.",
                    technicianId = technician.TechnicianId,
                    isActive = false
                });
            }

            // Preserve all bookings, payments and reviews.
            // Only deactivate the technician account.
            technician.User.IsActive = false;

            // Prevent the technician from receiving new bookings.
            technician.IsAvailable = false;
            technician.IsVerified = false;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Technician removed successfully. Previous bookings and reviews have been preserved.",
                technicianId = technician.TechnicianId,
                userId = technician.UserId,
                isActive = technician.User.IsActive,
                isAvailable = technician.IsAvailable,
                isVerified = technician.IsVerified
            });
        }

        // ACTIVATE USER
        [HttpPut("users/{id}/activate")]
        public async Task<IActionResult> ActivateUser(int id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
                return NotFound(new { message = "User not found." });

            user.IsActive = true;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "User activated successfully.",
                userId = user.UserId,
                isActive = user.IsActive
            });
        }

        // DEACTIVATE USER
        [HttpPut("users/{id}/deactivate")]
        public async Task<IActionResult> DeactivateUser(int id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserId == id);

            if (user == null)
                return NotFound(new { message = "User not found." });

            if (user.Role == "Admin")
                return BadRequest(new
                {
                    message = "Admin account cannot be deactivated."
                });

            user.IsActive = false;

            // If this user is a technician, also make the profile unavailable.
            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t => t.UserId == id);

            if (technician != null)
            {
                technician.IsAvailable = false;
                technician.IsVerified = false;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "User deactivated successfully.",
                userId = user.UserId,
                isActive = user.IsActive
            });
        }

        // ACTIVATE SERVICE
        [HttpPut("services/{id}/activate")]
        public async Task<IActionResult> ActivateService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id);

            if (service == null)
                return NotFound(new { message = "Service not found." });

            service.IsActive = true;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Service activated successfully.",
                serviceId = service.ServiceId,
                isActive = service.IsActive
            });
        }

        // DEACTIVATE SERVICE
        [HttpPut("services/{id}/deactivate")]
        public async Task<IActionResult> DeactivateService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id);

            if (service == null)
                return NotFound(new { message = "Service not found." });

            service.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Service deactivated successfully.",
                serviceId = service.ServiceId,
                isActive = service.IsActive
            });
        }

        // DELETE INACTIVE SERVICE
        [HttpDelete("services/{id}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == id);

            if (service == null)
                return NotFound(new
                {
                    message = "Service not found."
                });

            if (service.IsActive)
                return BadRequest(new
                {
                    message = "Only inactive services can be deleted."
                });

            var hasBookings = await _context.Bookings
                .AnyAsync(b => b.ServiceId == id);

            if (hasBookings)
                return Conflict(new
                {
                    message = "This service has booking records and cannot be deleted."
                });

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Inactive service deleted successfully."
            });
        }

        // CREATE SQL SERVER DATABASE BACKUP
        [HttpPost("backups/sql")]
        public async Task<IActionResult> CreateSqlBackup()
        {
            try
            {
                var directory = GetBackupDirectory();
                Directory.CreateDirectory(directory);

                var connection = _context.Database.GetDbConnection();
                var databaseName = connection.Database;

                if (string.IsNullOrWhiteSpace(databaseName))
                    return BadRequest(new
                    {
                        message = "Database name could not be determined."
                    });

                var fileName =
                    $"BorewellCare_DatabaseBackup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";

                var filePath = Path.Combine(directory, fileName);

                var wasClosed = connection.State == ConnectionState.Closed;

                if (wasClosed)
                    await connection.OpenAsync();

                try
                {
                    await using var command = connection.CreateCommand();

                    var safeDatabaseName =
                        "[" + databaseName.Replace("]", "]]") + "]";

                    var safeFilePath = filePath.Replace("'", "''");

                    command.CommandTimeout = 0;
                    command.CommandText =
                        $"BACKUP DATABASE {safeDatabaseName} " +
                        $"TO DISK = N'{safeFilePath}' WITH INIT, STATS = 10;";

                    await command.ExecuteNonQueryAsync();
                }
                finally
                {
                    if (wasClosed)
                        await connection.CloseAsync();
                }

                return Ok(new
                {
                    message = "SQL Server database backup created successfully.",
                    fileName,
                    createdAt = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "SQL backup failed.",
                    error = ex.Message
                });
            }
        }

        // CREATE EXCEL BACKUP WITH SEPARATE WORKSHEETS
        [HttpPost("backups/excel")]
        public async Task<IActionResult> CreateExcelBackup()
        {
            try
            {
                var directory = GetBackupDirectory();
                Directory.CreateDirectory(directory);

                var fileName =
                    $"BorewellCare_ExcelBackup_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                var filePath = Path.Combine(directory, fileName);

                var connection = _context.Database.GetDbConnection();
                var wasClosed = connection.State == ConnectionState.Closed;

                if (wasClosed)
                    await connection.OpenAsync();

                try
                {
                    using var workbook = new XLWorkbook();

                    var tables = _context.Model.GetEntityTypes()
                        .Select(entity => new
                        {
                            Schema = entity.GetSchema() ?? "dbo",
                            Table = entity.GetTableName()
                        })
                        .Where(x => !string.IsNullOrWhiteSpace(x.Table))
                        .GroupBy(x => $"{x.Schema}.{x.Table}",
                            StringComparer.OrdinalIgnoreCase)
                        .Select(g => g.First())
                        .ToList();

                    var usedSheetNames = new HashSet<string>(
                        StringComparer.OrdinalIgnoreCase);

                    foreach (var table in tables)
                    {
                        var sheetName = MakeSheetName(
                            table.Table!, usedSheetNames);

                        var worksheet = workbook.Worksheets.Add(sheetName);

                        var safeSchema = table.Schema.Replace("]", "]]");
                        var safeTable = table.Table!.Replace("]", "]]");

                        await using var command = connection.CreateCommand();

                        command.CommandText =
                            $"SELECT * FROM [{safeSchema}].[{safeTable}]";

                        command.CommandTimeout = 0;

                        await using var reader =
                            await command.ExecuteReaderAsync();

                        for (int column = 0;
                             column < reader.FieldCount;
                             column++)
                        {
                            var header = worksheet.Cell(1, column + 1);
                            header.Value = reader.GetName(column);
                            header.Style.Font.Bold = true;
                        }

                        int row = 2;

                        while (await reader.ReadAsync())
                        {
                            for (int column = 0;
                                 column < reader.FieldCount;
                                 column++)
                            {
                                var value = reader.GetValue(column);

                                worksheet.Cell(row, column + 1).Value =
                                    value == DBNull.Value
                                        ? ""
                                        : Convert.ToString(
                                            value,
                                            CultureInfo.InvariantCulture) ?? "";
                            }

                            row++;
                        }

                        worksheet.SheetView.FreezeRows(1);
                        worksheet.Columns().AdjustToContents();
                    }

                    if (workbook.Worksheets.Count == 0)
                    {
                        workbook.Worksheets.Add("Backup Information")
                            .Cell(1, 1).Value = "No database tables found.";
                    }

                    workbook.SaveAs(filePath);
                }
                finally
                {
                    if (wasClosed)
                        await connection.CloseAsync();
                }

                return Ok(new
                {
                    message = "Excel backup created successfully.",
                    fileName,
                    createdAt = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Excel backup failed.",
                    error = ex.Message
                });
            }
        }

        // BACKUP HISTORY
        [HttpGet("backups")]
        public IActionResult GetBackupHistory()
        {
            try
            {
                var directory = GetBackupDirectory();

                if (!Directory.Exists(directory))
                    return Ok(new List<object>());

                var backups = Directory.GetFiles(directory)
                    .Where(file =>
                        file.EndsWith(".bak",
                            StringComparison.OrdinalIgnoreCase) ||
                        file.EndsWith(".xlsx",
                            StringComparison.OrdinalIgnoreCase))
                    .Select(file =>
                    {
                        var info = new FileInfo(file);

                        return new
                        {
                            fileName = info.Name,
                            type = info.Extension.Equals(
                                ".bak",
                                StringComparison.OrdinalIgnoreCase)
                                    ? "SQL Server"
                                    : "Excel",
                            createdAt = info.CreationTime,
                            sizeBytes = info.Length,
                            sizeMB = Math.Round(
                                info.Length / 1048576.0, 2)
                        };
                    })
                    .OrderByDescending(x => x.createdAt)
                    .ToList();

                return Ok(backups);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Unable to load backup history.",
                    error = ex.Message
                });
            }
        }

        // DOWNLOAD BACKUP
        [HttpGet("backups/download/{fileName}")]
        public IActionResult DownloadBackup(string fileName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fileName) ||
                    fileName != Path.GetFileName(fileName))
                {
                    return BadRequest(new
                    {
                        message = "Invalid backup file name."
                    });
                }

                var extension = Path.GetExtension(fileName);

                if (!extension.Equals(".bak",
                        StringComparison.OrdinalIgnoreCase) &&
                    !extension.Equals(".xlsx",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message = "Unsupported backup file type."
                    });
                }

                var directory = GetBackupDirectory();
                var fullPath = Path.GetFullPath(
                    Path.Combine(directory, fileName));

                var expectedPrefix =
                    directory.TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                if (!fullPath.StartsWith(
                        expectedPrefix,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message = "Invalid backup path."
                    });
                }

                if (!System.IO.File.Exists(fullPath))
                    return NotFound(new
                    {
                        message = "Backup file not found."
                    });

                var contentType = extension.Equals(
                    ".xlsx",
                    StringComparison.OrdinalIgnoreCase)
                        ? ExcelContentType
                        : "application/octet-stream";

                return PhysicalFile(
                    fullPath,
                    contentType,
                    fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Unable to download backup.",
                    error = ex.Message
                });
            }
        }

        private static string MakeSheetName(
            string tableName,
            HashSet<string> usedNames)
        {
            var invalidCharacters = new[]
            {
                '[', ']', ':', '*', '?', '/', '\\'
            };

            foreach (var character in invalidCharacters)
                tableName = tableName.Replace(character, '_');

            var baseName = tableName.Length > 31
                ? tableName[..31]
                : tableName;

            var name = baseName;
            int counter = 1;

            while (!usedNames.Add(name))
            {
                var suffix = "_" + counter++;
                var allowedLength = 31 - suffix.Length;

                name = baseName[..Math.Min(
                    baseName.Length, allowedLength)] + suffix;
            }

            return name;
        }
    }

    public class ServiceRequest
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string ServiceName { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal BasePrice { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal PricePerFoot { get; set; }
    }
}
