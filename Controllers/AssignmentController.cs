using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for managing assignments and submissions
    /// </summary>
    [Authorize]
    public class AssignmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public AssignmentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // GET: Assignment
        public async Task<IActionResult> Index(string subjectFilter, string classFilter, string statusFilter)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var query = _context.Assignments.Include(a => a.Teacher).AsQueryable();

            // Filter based on user role
            if (currentUser?.Role == UserRole.Teacher)
            {
                query = query.Where(a => a.TeacherId == currentUser.Id);
            }
            else if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                if (studentProfile != null)
                {
                    query = query.Where(a => a.ClassName == studentProfile.Class);
                }
            }

            if (!string.IsNullOrEmpty(subjectFilter))
            {
                query = query.Where(a => a.Subject == subjectFilter);
            }

            if (!string.IsNullOrEmpty(classFilter))
            {
                query = query.Where(a => a.ClassName == classFilter);
            }

            if (!string.IsNullOrEmpty(statusFilter))
            {
                var now = DateTime.UtcNow;
                switch (statusFilter.ToLower())
                {
                    case "active":
                        query = query.Where(a => a.IsActive && a.DueDate > now);
                        break;
                    case "overdue":
                        query = query.Where(a => a.IsActive && a.DueDate <= now);
                        break;
                    case "inactive":
                        query = query.Where(a => !a.IsActive);
                        break;
                }
            }

            ViewBag.SubjectFilter = subjectFilter;
            ViewBag.ClassFilter = classFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.Subjects = await _context.Assignments.Select(a => a.Subject).Distinct().ToListAsync();
            ViewBag.Classes = await _context.Assignments.Select(a => a.ClassName).Distinct().ToListAsync();

            return View(await query.OrderByDescending(a => a.CreatedAt).ToListAsync());
        }

        // GET: Assignment/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var assignment = await _context.Assignments
                .Include(a => a.Teacher)
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);

            // Check if student can view this assignment
            if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                if (studentProfile == null || assignment.ClassName != studentProfile.Class)
                {
                    return Forbid();
                }

                // Get student's submission if exists
                var submission = assignment.Submissions.FirstOrDefault(s => s.StudentProfileId == studentProfile.Id);
                ViewBag.StudentSubmission = submission;
                ViewBag.StudentProfile = studentProfile;
            }

            return View(assignment);
        }

        // GET: Assignment/Create
        [Authorize(Roles = "Admin,Teacher")]
        public IActionResult Create()
        {
            ViewBag.AssignmentTypes = Enum.GetValues<AssignmentType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View();
        }

        // POST: Assignment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(Assignment assignment, IFormFile? attachmentFile)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                assignment.TeacherId = currentUser!.Id;

                // Handle file upload
                if (attachmentFile != null && attachmentFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "assignments");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + attachmentFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await attachmentFile.CopyToAsync(fileStream);
                    }

                    assignment.AttachmentPath = Path.Combine("uploads", "assignments", uniqueFileName);
                }

                _context.Add(assignment);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.AssignmentTypes = Enum.GetValues<AssignmentType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View(assignment);
        }

        // GET: Assignment/Submit/5
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int? id)
        {
            if (id == null) return NotFound();

            var assignment = await _context.Assignments
                .Include(a => a.Teacher)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var studentProfile = await _context.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.StudentId == currentUser!.Id);

            if (studentProfile == null || assignment.ClassName != studentProfile.Class)
            {
                return Forbid();
            }

            // Check if already submitted
            var existingSubmission = await _context.AssignmentSubmissions
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentProfileId == studentProfile.Id);

            if (existingSubmission != null)
            {
                return RedirectToAction("EditSubmission", new { id = existingSubmission.Id });
            }

            // Check if past due date
            if (assignment.DueDate < DateTime.UtcNow && !assignment.AllowLateSubmission)
            {
                TempData["ErrorMessage"] = "This assignment is past due and late submissions are not allowed.";
                return RedirectToAction("Details", new { id });
            }

            ViewBag.Assignment = assignment;
            ViewBag.StudentProfile = studentProfile;

            return View(new AssignmentSubmission { AssignmentId = assignment.Id, StudentProfileId = studentProfile.Id });
        }

        // POST: Assignment/Submit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(AssignmentSubmission submission, IFormFile? submissionFile)
        {
            if (ModelState.IsValid)
            {
                var assignment = await _context.Assignments.FindAsync(submission.AssignmentId);
                if (assignment == null) return NotFound();

                submission.IsLate = DateTime.UtcNow > assignment.DueDate;
                submission.Status = submission.IsLate ? SubmissionStatus.Late : SubmissionStatus.Submitted;

                // Handle file upload
                if (submissionFile != null && submissionFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "submissions");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + submissionFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await submissionFile.CopyToAsync(fileStream);
                    }

                    submission.FilePath = Path.Combine("uploads", "submissions", uniqueFileName);
                    submission.FileName = submissionFile.FileName;
                    submission.FileSize = submissionFile.Length;
                    submission.FileType = submissionFile.ContentType;
                }

                _context.Add(submission);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Assignment submitted successfully!";
                return RedirectToAction("Details", new { id = submission.AssignmentId });
            }

            var assignmentData = await _context.Assignments
                .Include(a => a.Teacher)
                .FirstOrDefaultAsync(a => a.Id == submission.AssignmentId);

            var currentUser = await _userManager.GetUserAsync(User);
            var studentProfile = await _context.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.StudentId == currentUser!.Id);

            ViewBag.Assignment = assignmentData;
            ViewBag.StudentProfile = studentProfile;

            return View(submission);
        }

        // GET: Assignment/Grade/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Grade(int? id)
        {
            if (id == null) return NotFound();

            var submission = await _context.AssignmentSubmissions
                .Include(s => s.Assignment)
                .Include(s => s.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && submission.Assignment.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            return View(submission);
        }

        // POST: Assignment/Grade/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Grade(int id, int marksObtained, string teacherFeedback)
        {
            var submission = await _context.AssignmentSubmissions
                .Include(s => s.Assignment)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && submission.Assignment.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            submission.MarksObtained = marksObtained;
            submission.TeacherFeedback = teacherFeedback;
            submission.Status = SubmissionStatus.Graded;
            submission.GradedAt = DateTime.UtcNow;
            submission.GradedById = currentUser!.Id;

            _context.Update(submission);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Assignment graded successfully!";
            return RedirectToAction("Details", new { id = submission.AssignmentId });
        }

        // GET: Assignment/Submissions/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Submissions(int? id)
        {
            if (id == null) return NotFound();

            var assignment = await _context.Assignments
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && assignment.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            // Get all students in the class to show who hasn't submitted
            var classStudents = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Where(sp => sp.Class == assignment.ClassName && sp.IsActive)
                .ToListAsync();

            ViewBag.ClassStudents = classStudents;
            ViewBag.Assignment = assignment;

            return View(assignment.Submissions.OrderBy(s => s.StudentProfile.Student.LastName).ToList());
        }

        // GET: Assignment/Edit/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var assignment = await _context.Assignments.FindAsync(id);
            if (assignment == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && assignment.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            ViewBag.AssignmentTypes = Enum.GetValues<AssignmentType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View(assignment);
        }

        // POST: Assignment/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int id, Assignment assignment, IFormFile? attachmentFile)
        {
            if (id != assignment.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser?.Role == UserRole.Teacher && assignment.TeacherId != currentUser.Id)
                    {
                        return Forbid();
                    }

                    assignment.UpdatedAt = DateTime.UtcNow;

                    // Handle file upload
                    if (attachmentFile != null && attachmentFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "assignments");
                        Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = Guid.NewGuid().ToString() + "_" + attachmentFile.FileName;
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await attachmentFile.CopyToAsync(fileStream);
                        }

                        assignment.AttachmentPath = Path.Combine("uploads", "assignments", uniqueFileName);
                    }

                    _context.Update(assignment);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AssignmentExists(assignment.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.AssignmentTypes = Enum.GetValues<AssignmentType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View(assignment);
        }

        private bool AssignmentExists(int id)
        {
            return _context.Assignments.Any(e => e.Id == id);
        }
    }
}
