using BorewellService.DAL.Data;
using BorewellService.Entities.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace BorewellService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly BorewellDbContext _context;

        public CustomersController(BorewellDbContext context)
        {
            _context = context;
        }

        // GET: api/customers
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Customer>>> GetCustomers()
        {
            var customers = await _context.Customers
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return Ok(customers);
        }

        // GET: api/customers/1
        [HttpGet("{id}")]
        public async Task<ActionResult<Customer>> GetCustomer(int id)
        {
            var customer = await _context.Customers
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.CustomerId == id);

            if (customer == null)
            {
                return NotFound(new
                {
                    message = "Customer not found."
                });
            }

            return Ok(customer);
        }

        // POST: api/customers
        [HttpPost]
        public async Task<ActionResult<Customer>> CreateCustomer(Customer customer)
        {
            customer.CustomerId = 0;
            customer.CreatedAt = DateTime.UtcNow;

            var userExists = await _context.Users
                .AnyAsync(u => u.UserId == customer.UserId);

            if (!userExists)
            {
                return BadRequest(new
                {
                    message = "The specified user does not exist."
                });
            }

            _context.Customers.Add(customer);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCustomer),
                new { id = customer.CustomerId },
                customer);
        }

        // PUT: api/customers/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCustomer(
            int id,
            Customer customer)
        {
            if (id != customer.CustomerId)
            {
                return BadRequest(new
                {
                    message = "Customer ID does not match."
                });
            }

            var existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == id);

            if (existingCustomer == null)
            {
                return NotFound(new
                {
                    message = "Customer not found."
                });
            }

            existingCustomer.Address = customer.Address;
            existingCustomer.City = customer.City;
            existingCustomer.State = customer.State;
            existingCustomer.Pincode = customer.Pincode;
            existingCustomer.Latitude = customer.Latitude;
            existingCustomer.Longitude = customer.Longitude;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}