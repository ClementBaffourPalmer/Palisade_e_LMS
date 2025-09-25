using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    public class SupportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SupportController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Support
        public IActionResult Index()
        {
            return View();
        }

        // GET: Support/Contact
        public IActionResult Contact()
        {
            return View();
        }

        // POST: Support/Contact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(string name, string email, string subject, string message, string issueType)
        {
            if (ModelState.IsValid)
            {
                var supportTicket = new SupportTicket
                {
                    Name = name,
                    Email = email,
                    Subject = subject,
                    Message = message,
                    IssueType = issueType,
                    Status = "Open",
                    CreatedAt = DateTime.UtcNow,
                    Priority = GetPriorityByIssueType(issueType)
                };

                _context.SupportTickets.Add(supportTicket);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Your support request has been submitted successfully. We will get back to you within 24 hours.";
                return RedirectToAction(nameof(Contact));
            }

            return View();
        }

        // GET: Support/FAQ
        public IActionResult FAQ()
        {
            return View();
        }

        // GET: Support/LoginHelp
        public IActionResult LoginHelp()
        {
            return View();
        }

        private string GetPriorityByIssueType(string issueType)
        {
            return issueType switch
            {
                "Login Issues" => "High",
                "Technical Problem" => "High",
                "Account Access" => "High",
                "Password Reset" => "Medium",
                "General Inquiry" => "Low",
                _ => "Medium"
            };
        }
    }
}
