using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for managing class schedules and timetables
    /// </summary>
    [Authorize]
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ScheduleController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Schedule
        public async Task<IActionResult> Index(string classFilter, string teacherFilter, string termFilter)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var query = _context.Schedules.Include(s => s.Teacher).AsQueryable();

            // Filter based on user role
            if (currentUser?.Role == UserRole.Teacher)
            {
                query = query.Where(s => s.TeacherId == currentUser.Id);
            }
            else if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                if (studentProfile != null)
                {
                    query = query.Where(s => s.ClassName == studentProfile.Class);
                }
            }

            if (!string.IsNullOrEmpty(classFilter))
            {
                query = query.Where(s => s.ClassName == classFilter);
            }

            if (!string.IsNullOrEmpty(teacherFilter))
            {
                query = query.Where(s => s.TeacherId == teacherFilter);
            }

            if (!string.IsNullOrEmpty(termFilter))
            {
                query = query.Where(s => s.AcademicTerm == termFilter);
            }

            ViewBag.ClassFilter = classFilter;
            ViewBag.TeacherFilter = teacherFilter;
            ViewBag.TermFilter = termFilter;
            ViewBag.Classes = await _context.Schedules.Select(s => s.ClassName).Distinct().ToListAsync();
            ViewBag.Teachers = await _context.Users.Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName }).ToListAsync();
            ViewBag.Terms = await _context.Schedules.Select(s => s.AcademicTerm).Distinct().ToListAsync();

            var schedules = await query.Where(s => s.IsActive)
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            return View(schedules);
        }

        // GET: Schedule/MyTimetable (for students)
        public async Task<IActionResult> MyTimetable()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role != UserRole.Student)
            {
                return RedirectToAction(nameof(Index));
            }

            var studentProfile = await _context.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);

            if (studentProfile == null) return NotFound();

            return await Timetable(studentProfile.Class);
        }

        // GET: Schedule/Timetable
        public async Task<IActionResult> Timetable(string className)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            // If student, get their class
            if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                className = studentProfile?.Class;
            }

            if (string.IsNullOrEmpty(className))
            {
                ViewBag.Classes = await _context.Schedules.Select(s => s.ClassName).Distinct().ToListAsync();
                return View("SelectClass");
            }

            var schedules = await _context.Schedules
                .Include(s => s.Teacher)
                .Where(s => s.ClassName == className && s.IsActive)
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            // Group by day of week for timetable display
            var timetableData = schedules.GroupBy(s => s.DayOfWeek)
                .ToDictionary(g => g.Key, g => g.OrderBy(s => s.StartTime).ToList());

            ViewBag.ClassName = className;
            ViewBag.TimetableData = timetableData;

            return View();
        }

        // GET: Schedule/Create
        [Authorize(Roles = "Admin,Teacher")]
        public IActionResult Create()
        {
            ViewBag.Teachers = _context.Users.Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName }).ToList();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            ViewBag.DaysOfWeek = Enum.GetValues<DayOfWeek>();

            return View();
        }

        // POST: Schedule/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(Schedule schedule)
        {
            if (ModelState.IsValid)
            {
                // Check for time conflicts
                var conflict = await _context.Schedules
                    .AnyAsync(s => s.TeacherId == schedule.TeacherId &&
                                  s.DayOfWeek == schedule.DayOfWeek &&
                                  s.IsActive &&
                                  ((s.StartTime <= schedule.StartTime && s.EndTime > schedule.StartTime) ||
                                   (s.StartTime < schedule.EndTime && s.EndTime >= schedule.EndTime) ||
                                   (s.StartTime >= schedule.StartTime && s.EndTime <= schedule.EndTime)));

                if (conflict)
                {
                    ModelState.AddModelError("", "Time conflict detected with existing schedule for this teacher.");
                }
                else
                {
                    _context.Add(schedule);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewBag.Teachers = _context.Users.Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName }).ToList();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            ViewBag.DaysOfWeek = Enum.GetValues<DayOfWeek>();

            return View(schedule);
        }

        // GET: Schedule/Edit/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var schedule = await _context.Schedules.FindAsync(id);
            if (schedule == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && schedule.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            ViewBag.Teachers = _context.Users.Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName }).ToList();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            ViewBag.DaysOfWeek = Enum.GetValues<DayOfWeek>();

            return View(schedule);
        }

        // POST: Schedule/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int id, Schedule schedule)
        {
            if (id != schedule.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser?.Role == UserRole.Teacher && schedule.TeacherId != currentUser.Id)
                    {
                        return Forbid();
                    }

                    // Check for time conflicts (excluding current schedule)
                    var conflict = await _context.Schedules
                        .AnyAsync(s => s.Id != schedule.Id &&
                                      s.TeacherId == schedule.TeacherId &&
                                      s.DayOfWeek == schedule.DayOfWeek &&
                                      s.IsActive &&
                                      ((s.StartTime <= schedule.StartTime && s.EndTime > schedule.StartTime) ||
                                       (s.StartTime < schedule.EndTime && s.EndTime >= schedule.EndTime) ||
                                       (s.StartTime >= schedule.StartTime && s.EndTime <= schedule.EndTime)));

                    if (conflict)
                    {
                        ModelState.AddModelError("", "Time conflict detected with existing schedule for this teacher.");
                    }
                    else
                    {
                        _context.Update(schedule);
                        await _context.SaveChangesAsync();
                        return RedirectToAction(nameof(Index));
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ScheduleExists(schedule.Id))
                        return NotFound();
                    throw;
                }
            }

            ViewBag.Teachers = _context.Users.Where(u => u.Role == UserRole.Teacher)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName }).ToList();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            ViewBag.DaysOfWeek = Enum.GetValues<DayOfWeek>();

            return View(schedule);
        }

        // GET: Schedule/Delete/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var schedule = await _context.Schedules
                .Include(s => s.Teacher)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && schedule.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            return View(schedule);
        }

        // POST: Schedule/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var schedule = await _context.Schedules.FindAsync(id);
            if (schedule != null)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.Role == UserRole.Teacher && schedule.TeacherId != currentUser.Id)
                {
                    return Forbid();
                }

                schedule.IsActive = false; // Soft delete
                _context.Update(schedule);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ScheduleExists(int id)
        {
            return _context.Schedules.Any(e => e.Id == id);
        }
    }
}
