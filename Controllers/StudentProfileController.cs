using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for managing student profiles and related information
    /// </summary>
    [Authorize]
    public class StudentProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentProfileController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: StudentProfile
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Index(string searchString, string classFilter, string levelFilter)
        {
            var profiles = _context.StudentProfiles
                .Include(sp => sp.Student)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                profiles = profiles.Where(sp => 
                    sp.Student.FirstName.Contains(searchString) ||
                    sp.Student.LastName.Contains(searchString) ||
                    sp.StudentNumber.Contains(searchString));
            }

            if (!string.IsNullOrEmpty(classFilter))
            {
                profiles = profiles.Where(sp => sp.Class == classFilter);
            }

            if (!string.IsNullOrEmpty(levelFilter) && Enum.TryParse<AcademicLevel>(levelFilter, out var level))
            {
                profiles = profiles.Where(sp => sp.AcademicLevel == level);
            }

            ViewBag.SearchString = searchString;
            ViewBag.ClassFilter = classFilter;
            ViewBag.LevelFilter = levelFilter;
            ViewBag.Classes = await _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToListAsync();
            ViewBag.Levels = Enum.GetValues<AcademicLevel>();

            return View(await profiles.OrderBy(sp => sp.Class).ThenBy(sp => sp.Student.LastName).ToListAsync());
        }

        // GET: StudentProfile/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var studentProfile = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Include(sp => sp.AttendanceRecords.OrderByDescending(a => a.Date).Take(10))
                .Include(sp => sp.PromotionHistory.OrderByDescending(p => p.PromotionDate))
                .Include(sp => sp.ParentRelations)
                    .ThenInclude(pr => pr.Parent)
                    .ThenInclude(p => p.User)
                .Include(sp => sp.AssignmentSubmissions.OrderByDescending(a => a.SubmittedAt).Take(5))
                    .ThenInclude(asub => asub.Assignment)
                .FirstOrDefaultAsync(sp => sp.Id == id);

            if (studentProfile == null) return NotFound();

            // Check authorization - students can only view their own profile
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Student && studentProfile.StudentId != currentUser.Id)
            {
                return Forbid();
            }

            return View(studentProfile);
        }

        // GET: StudentProfile/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewBag.Students = _context.Users
                .Where(u => u.Role == UserRole.Student && !_context.StudentProfiles.Any(sp => sp.StudentId == u.Id))
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToList();
            ViewBag.AcademicLevels = Enum.GetValues<AcademicLevel>();
            return View();
        }

        // POST: StudentProfile/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(StudentProfile studentProfile)
        {
            if (ModelState.IsValid)
            {
                // Generate unique student number
                studentProfile.StudentNumber = await GenerateStudentNumber();
                
                _context.Add(studentProfile);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Students = _context.Users
                .Where(u => u.Role == UserRole.Student && !_context.StudentProfiles.Any(sp => sp.StudentId == u.Id))
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToList();
            ViewBag.AcademicLevels = Enum.GetValues<AcademicLevel>();
            return View(studentProfile);
        }

        // GET: StudentProfile/Edit/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var studentProfile = await _context.StudentProfiles.FindAsync(id);
            if (studentProfile == null) return NotFound();

            ViewBag.AcademicLevels = Enum.GetValues<AcademicLevel>();
            return View(studentProfile);
        }

        // POST: StudentProfile/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int id, StudentProfile studentProfile)
        {
            if (id != studentProfile.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(studentProfile);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StudentProfileExists(studentProfile.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.AcademicLevels = Enum.GetValues<AcademicLevel>();
            return View(studentProfile);
        }

        // GET: StudentProfile/Promote/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Promote(int? id)
        {
            if (id == null) return NotFound();

            var studentProfile = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .FirstOrDefaultAsync(sp => sp.Id == id);

            if (studentProfile == null) return NotFound();

            var promotion = new ClassPromotion
            {
                StudentProfileId = studentProfile.Id,
                FromClass = studentProfile.Class,
                FromLevel = studentProfile.AcademicLevel,
                AcademicYear = DateTime.Now.Year + "/" + (DateTime.Now.Year + 1),
                PromotionDate = DateTime.Now
            };

            ViewBag.StudentProfile = studentProfile;
            ViewBag.AcademicLevels = Enum.GetValues<AcademicLevel>();
            ViewBag.PromotionStatuses = Enum.GetValues<PromotionStatus>();

            return View(promotion);
        }

        // POST: StudentProfile/Promote/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Promote(ClassPromotion promotion)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                promotion.ApprovedById = currentUser!.Id;

                _context.Add(promotion);

                // Update student's current class and level if promoted
                if (promotion.Status == PromotionStatus.Promoted)
                {
                    var studentProfile = await _context.StudentProfiles.FindAsync(promotion.StudentProfileId);
                    if (studentProfile != null)
                    {
                        studentProfile.Class = promotion.ToClass;
                        studentProfile.AcademicLevel = promotion.ToLevel;
                        _context.Update(studentProfile);
                    }
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Details), new { id = promotion.StudentProfileId });
            }

            var student = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .FirstOrDefaultAsync(sp => sp.Id == promotion.StudentProfileId);

            ViewBag.StudentProfile = student;
            ViewBag.AcademicLevels = Enum.GetValues<AcademicLevel>();
            ViewBag.PromotionStatuses = Enum.GetValues<PromotionStatus>();

            return View(promotion);
        }

        private bool StudentProfileExists(int id)
        {
            return _context.StudentProfiles.Any(e => e.Id == id);
        }

        private async Task<string> GenerateStudentNumber()
        {
            var year = DateTime.Now.Year.ToString();
            var lastStudent = await _context.StudentProfiles
                .Where(sp => sp.StudentNumber.StartsWith(year))
                .OrderByDescending(sp => sp.StudentNumber)
                .FirstOrDefaultAsync();

            if (lastStudent == null)
            {
                return year + "001";
            }

            var lastNumber = int.Parse(lastStudent.StudentNumber.Substring(4));
            return year + (lastNumber + 1).ToString("D3");
        }
    }
}
