using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for parent portal functionality
    /// </summary>
    [Authorize(Roles = "Parent,Admin")]
    public class ParentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ParentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Parent Dashboard
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var parent = await _context.ParentGuardians
                .Include(pg => pg.StudentRelations)
                    .ThenInclude(sr => sr.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Include(pg => pg.Notifications.Where(n => !n.IsRead).OrderByDescending(n => n.SentAt).Take(5))
                .FirstOrDefaultAsync(pg => pg.UserId == currentUser!.Id);

            if (parent == null)
            {
                return RedirectToAction("CreateProfile");
            }

            // Get recent activity for children
            var studentIds = parent.StudentRelations.Select(sr => sr.StudentProfileId).ToList();
            
            var recentAttendance = await _context.Attendances
                .Include(a => a.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Where(a => studentIds.Contains(a.StudentProfileId) && a.Date >= DateTime.Today.AddDays(-7))
                .OrderByDescending(a => a.Date)
                .Take(10)
                .ToListAsync();

            var recentAssignments = await _context.AssignmentSubmissions
                .Include(asub => asub.Assignment)
                .Include(asub => asub.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Where(asub => studentIds.Contains(asub.StudentProfileId))
                .OrderByDescending(asub => asub.SubmittedAt)
                .Take(5)
                .ToListAsync();

            var recentQuizResults = await _context.QuizResults
                .Include(qr => qr.Quiz)
                .Include(qr => qr.Student)
                .Where(qr => parent.StudentRelations.Any(sr => sr.StudentProfile.StudentId == qr.StudentId))
                .OrderByDescending(qr => qr.CompletedAt)
                .Take(5)
                .ToListAsync();

            ViewBag.Parent = parent;
            ViewBag.RecentAttendance = recentAttendance;
            ViewBag.RecentAssignments = recentAssignments;
            ViewBag.RecentQuizResults = recentQuizResults;

            return View();
        }

        // GET: Parent/CreateProfile
        [AllowAnonymous]
        public IActionResult CreateProfile()
        {
            return View();
        }

        // POST: Parent/CreateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> CreateProfile(ParentGuardian parentGuardian)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                parentGuardian.UserId = currentUser!.Id;

                _context.Add(parentGuardian);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(parentGuardian);
        }

        // GET: Parent/Children
        public async Task<IActionResult> Children()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var parent = await _context.ParentGuardians
                .Include(pg => pg.StudentRelations)
                    .ThenInclude(sr => sr.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(pg => pg.UserId == currentUser!.Id);

            if (parent == null) return RedirectToAction("CreateProfile");

            return View(parent.StudentRelations.Where(sr => sr.IsActive).ToList());
        }

        // GET: Parent/ChildDetails/5
        public async Task<IActionResult> ChildDetails(int? id)
        {
            if (id == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var studentRelation = await _context.ParentStudentRelations
                .Include(psr => psr.Parent)
                .Include(psr => psr.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Include(psr => psr.StudentProfile.AttendanceRecords.OrderByDescending(a => a.Date).Take(10))
                .Include(psr => psr.StudentProfile.AssignmentSubmissions.OrderByDescending(a => a.SubmittedAt).Take(10))
                    .ThenInclude(asub => asub.Assignment)
                .FirstOrDefaultAsync(psr => psr.StudentProfileId == id && psr.Parent.UserId == currentUser!.Id);

            if (studentRelation == null) return NotFound();

            // Get quiz results for this student
            var quizResults = await _context.QuizResults
                .Include(qr => qr.Quiz)
                .Where(qr => qr.StudentId == studentRelation.StudentProfile.StudentId)
                .OrderByDescending(qr => qr.CompletedAt)
                .Take(10)
                .ToListAsync();

            ViewBag.QuizResults = quizResults;

            return View(studentRelation);
        }

        // GET: Parent/Attendance/5
        public async Task<IActionResult> Attendance(int? id, DateTime? startDate, DateTime? endDate)
        {
            if (id == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var studentRelation = await _context.ParentStudentRelations
                .Include(psr => psr.Parent)
                .Include(psr => psr.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(psr => psr.StudentProfileId == id && psr.Parent.UserId == currentUser!.Id);

            if (studentRelation == null || !studentRelation.CanViewAttendance) return NotFound();

            // Default to current month
            startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            endDate ??= startDate.Value.AddMonths(1).AddDays(-1);

            var attendanceRecords = await _context.Attendances
                .Where(a => a.StudentProfileId == id && a.Date >= startDate && a.Date <= endDate)
                .OrderBy(a => a.Date)
                .ToListAsync();

            ViewBag.StudentProfile = studentRelation.StudentProfile;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;

            return View(attendanceRecords);
        }

        // GET: Parent/Assignments/5
        public async Task<IActionResult> Assignments(int? id)
        {
            if (id == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var studentRelation = await _context.ParentStudentRelations
                .Include(psr => psr.Parent)
                .Include(psr => psr.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(psr => psr.StudentProfileId == id && psr.Parent.UserId == currentUser!.Id);

            if (studentRelation == null) return NotFound();

            var assignments = await _context.AssignmentSubmissions
                .Include(asub => asub.Assignment)
                .Where(asub => asub.StudentProfileId == id)
                .OrderByDescending(asub => asub.SubmittedAt)
                .ToListAsync();

            ViewBag.StudentProfile = studentRelation.StudentProfile;

            return View(assignments);
        }

        // GET: Parent/Notifications
        public async Task<IActionResult> Notifications()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var parent = await _context.ParentGuardians
                .FirstOrDefaultAsync(pg => pg.UserId == currentUser!.Id);

            if (parent == null) return RedirectToAction("CreateProfile");

            var notifications = await _context.ParentNotifications
                .Include(pn => pn.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Where(pn => pn.ParentId == parent.Id)
                .OrderByDescending(pn => pn.SentAt)
                .ToListAsync();

            return View(notifications);
        }

        // POST: Parent/MarkNotificationRead/5
        [HttpPost]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var parent = await _context.ParentGuardians
                .FirstOrDefaultAsync(pg => pg.UserId == currentUser!.Id);

            if (parent == null) return NotFound();

            var notification = await _context.ParentNotifications
                .FirstOrDefaultAsync(pn => pn.Id == id && pn.ParentId == parent.Id);

            if (notification != null)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // GET: Parent/Messages
        public async Task<IActionResult> Messages()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            
            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == currentUser!.Id || m.ReceiverId == currentUser.Id)
                .Where(m => !m.IsDeleted)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            return View(messages);
        }

        // GET: Parent/SendMessage
        public async Task<IActionResult> SendMessage(string? to)
        {
            var teachers = await _context.Users
                .Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToListAsync();

            ViewBag.Teachers = teachers;
            ViewBag.ToUserId = to;

            return View();
        }

        // POST: Parent/SendMessage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(Message message)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                message.SenderId = currentUser!.Id;
                message.SentAt = DateTime.UtcNow;

                _context.Add(message);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Message sent successfully.";
                return RedirectToAction(nameof(Messages));
            }

            var teachers = await _context.Users
                .Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToListAsync();

            ViewBag.Teachers = teachers;
            return View(message);
        }

        // GET: Parent/LinkChild
        public async Task<IActionResult> LinkChild()
        {
            return View();
        }

        // POST: Parent/LinkChild
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkChild(string studentNumber, string relationshipType)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var parent = await _context.ParentGuardians
                .FirstOrDefaultAsync(pg => pg.UserId == currentUser!.Id);

            if (parent == null) return RedirectToAction("CreateProfile");

            var studentProfile = await _context.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.StudentNumber == studentNumber && sp.IsActive);

            if (studentProfile == null)
            {
                ModelState.AddModelError("", "Student not found with the provided student number.");
                return View();
            }

            // Check if relationship already exists
            var existingRelation = await _context.ParentStudentRelations
                .FirstOrDefaultAsync(psr => psr.ParentId == parent.Id && psr.StudentProfileId == studentProfile.Id);

            if (existingRelation != null)
            {
                ModelState.AddModelError("", "You are already linked to this student.");
                return View();
            }

            var relation = new ParentStudentRelation
            {
                ParentId = parent.Id,
                StudentProfileId = studentProfile.Id,
                RelationshipType = relationshipType
            };

            _context.Add(relation);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Child linked successfully to your account.";
            return RedirectToAction(nameof(Children));
        }
    }
}
