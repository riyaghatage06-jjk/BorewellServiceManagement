using Microsoft.AspNetCore.Mvc;

namespace BorewellService.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Services()
        {
            return View();
        }

        [HttpGet]
        public IActionResult BookService()
        {
            return View();
        }

        [HttpPost]
        public IActionResult BookService(
            string customerName,
            string phoneNumber,
            string service,
            DateTime bookingDate,
            string address,
            string description)
        {
            ViewBag.CustomerName = customerName;
            ViewBag.PhoneNumber = phoneNumber;
            ViewBag.Service = service;
            ViewBag.BookingDate = bookingDate.ToString("dd MMM yyyy");
            ViewBag.Address = address;
            ViewBag.Description = description;

            return View("BookingConfirmation");
        }

        public IActionResult Bookings()
        {
            return View();
        }

        public IActionResult Login()
        {
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }

        public IActionResult ForgotPassword()
        {
            return View();
        }

        public IActionResult Dashboard()
        {
            return RedirectToAction("Bookings");
        }

        public IActionResult TechnicianDashboard()
        {
            return View();
        }

        public IActionResult AdminDashboard()
        {
            return View();
        }

        public IActionResult Reviews()
        {
            return View();
        }
        public IActionResult TechnicianReviews()
        {
            return View();
        }
    }
}