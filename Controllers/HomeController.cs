using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Palisade_e_LMS.Models;
using Palisade_e_LMS.Data;
using System.Security.Claims;
using System.Diagnostics;

namespace Palisade_e_LMS.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public HomeController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    // Check user's actual roles from Identity
                    var userRoles = await _userManager.GetRolesAsync(user);
                    
                    if (userRoles.Contains("Admin"))
                        return RedirectToAction("Index", "Admin");
                    else if (userRoles.Contains("Teacher"))
                        return RedirectToAction("Index", "Teacher");
                    else if (userRoles.Contains("Student"))
                        return RedirectToAction("Index", "Student");
                }
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public async Task<IActionResult> InitializeDatabase()
        {
            try
            {
                await _context.Database.EnsureCreatedAsync();
                
                // Create roles if they don't exist
                string[] roles = { "Admin", "Teacher", "Student" };
                foreach (var role in roles)
                {
                    if (!await _roleManager.RoleExistsAsync(role))
                    {
                        await _roleManager.CreateAsync(new IdentityRole(role));
                    }
                }
                
                // Create default admin user
                if (await _userManager.FindByEmailAsync("admin@palisade.com") == null)
                {
                    var adminUser = new ApplicationUser
                    {
                        UserName = "admin@palisade.com",
                        Email = "admin@palisade.com",
                        FirstName = "System",
                        LastName = "Administrator",
                        Role = UserRole.Admin,
                        EmailConfirmed = true
                    };

                    var result = await _userManager.CreateAsync(adminUser, "Admin123!");
                    if (result.Succeeded)
                    {
                        await _userManager.AddToRoleAsync(adminUser, "Admin");
                    }
                }
                
                return Json(new { success = true, message = "Database initialized successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
