using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for managing student attendance tracking
    /// </summary>
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AttendanceController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Attendance
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Index(string classFilter, DateTime? dateFilter)
        {
            var query = _context.Attendances
                .Include(a => a.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Include(a => a.RecordedBy)
                .AsQueryable();

            if (!string.IsNullOrEmpty(classFilter))
            {
                query = query.Where(a => a.StudentProfile.Class == classFilter);
            }

            if (dateFilter.HasValue)
            {
                query = query.Where(a => a.Date.Date == dateFilter.Value.Date);
            }
            else
            {
                // Default to today's attendance
                query = query.Where(a => a.Date.Date == DateTime.Today);
            }

            ViewBag.ClassFilter = classFilter;
            ViewBag.DateFilter = dateFilter ?? DateTime.Today;
            ViewBag.Classes = await _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToListAsync();

            return View(await query.OrderBy(a => a.StudentProfile.Class)
                .ThenBy(a => a.StudentProfile.Student.LastName).ToListAsync());
        }

        // GET: Attendance/TakeAttendance
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> TakeAttendance(string className, DateTime? date)
        {
            date ??= DateTime.Today;

            if (string.IsNullOrEmpty(className))
            {
                ViewBag.Classes = await _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToListAsync();
                ViewBag.SelectedDate = date;
                return View("SelectClass");
            }

            var students = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Where(sp => sp.Class == className && sp.IsActive)
                .OrderBy(sp => sp.Student.LastName)
                .ToListAsync();

            // Get existing attendance for the date
            var existingAttendance = await _context.Attendances
                .Where(a => a.Date.Date == date.Value.Date && a.StudentProfile.Class == className)
                .ToDictionaryAsync(a => a.StudentProfileId, a => a);

            var attendanceList = students.Select(student => new Attendance
            {
                StudentProfileId = student.Id,
                StudentProfile = student,
                Date = date.Value,
                Status = existingAttendance.ContainsKey(student.Id) 
                    ? existingAttendance[student.Id].Status 
                    : AttendanceStatus.Present,
                TimeIn = existingAttendance.ContainsKey(student.Id) 
                    ? existingAttendance[student.Id].TimeIn 
                    : DateTime.Now.TimeOfDay,
                Remarks = existingAttendance.ContainsKey(student.Id) 
                    ? existingAttendance[student.Id].Remarks 
                    : string.Empty,
                Id = existingAttendance.ContainsKey(student.Id) 
                    ? existingAttendance[student.Id].Id 
                    : 0
            }).ToList();

            ViewBag.ClassName = className;
            ViewBag.Date = date;
            ViewBag.AttendanceStatuses = Enum.GetValues<AttendanceStatus>();

            return View(attendanceList);
        }

        // POST: Attendance/TakeAttendance
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> TakeAttendance(List<Attendance> attendanceList, string className, DateTime date)
        {
            if (attendanceList == null || !attendanceList.Any())
            {
                return RedirectToAction(nameof(TakeAttendance), new { className, date });
            }

            var currentUser = await _userManager.GetUserAsync(User);

            foreach (var attendance in attendanceList)
            {
                attendance.Date = date;
                attendance.RecordedById = currentUser!.Id;
                attendance.RecordedAt = DateTime.UtcNow;

                if (attendance.Id == 0)
                {
                    // New attendance record
                    _context.Attendances.Add(attendance);
                }
                else
                {
                    // Update existing record
                    var existing = await _context.Attendances.FindAsync(attendance.Id);
                    if (existing != null)
                    {
                        existing.Status = attendance.Status;
                        existing.TimeIn = attendance.TimeIn;
                        existing.TimeOut = attendance.TimeOut;
                        existing.Remarks = attendance.Remarks;
                        existing.RecordedById = currentUser.Id;
                        existing.RecordedAt = DateTime.UtcNow;
                    }
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Attendance for {className} on {date:yyyy-MM-dd} has been saved successfully.";
            return RedirectToAction(nameof(Index), new { classFilter = className, dateFilter = date });
        }

        // GET: Attendance/MyAttendance (for students)
        public async Task<IActionResult> MyAttendance(DateTime? startDate, DateTime? endDate)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role != UserRole.Student)
            {
                return RedirectToAction(nameof(Index));
            }

            var studentProfile = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);

            if (studentProfile == null) return NotFound();

            return await StudentReport(studentProfile.Id, startDate, endDate);
        }

        // GET: Attendance/StudentReport/5
        public async Task<IActionResult> StudentReport(int? id, DateTime? startDate, DateTime? endDate)
        {
            if (id == null) return NotFound();

            var studentProfile = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .FirstOrDefaultAsync(sp => sp.Id == id);

            if (studentProfile == null) return NotFound();

            // Check authorization - students can only view their own attendance
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Student && studentProfile.StudentId != currentUser.Id)
            {
                return Forbid();
            }

            // Default to current month if no dates provided
            startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            endDate ??= startDate.Value.AddMonths(1).AddDays(-1);

            var attendanceRecords = await _context.Attendances
                .Where(a => a.StudentProfileId == id && a.Date >= startDate && a.Date <= endDate)
                .OrderBy(a => a.Date)
                .ToListAsync();

            // Calculate statistics
            var totalDays = attendanceRecords.Count;
            var presentDays = attendanceRecords.Count(a => a.Status == AttendanceStatus.Present);
            var absentDays = attendanceRecords.Count(a => a.Status == AttendanceStatus.Absent);
            var lateDays = attendanceRecords.Count(a => a.Status == AttendanceStatus.Late);
            var excusedDays = attendanceRecords.Count(a => a.Status == AttendanceStatus.Excused);

            ViewBag.StudentProfile = studentProfile;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.TotalDays = totalDays;
            ViewBag.PresentDays = presentDays;
            ViewBag.AbsentDays = absentDays;
            ViewBag.LateDays = lateDays;
            ViewBag.ExcusedDays = excusedDays;
            ViewBag.AttendancePercentage = totalDays > 0 ? Math.Round((double)presentDays / totalDays * 100, 2) : 0;

            return View(attendanceRecords);
        }

        // GET: Attendance/ClassReport
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> ClassReport(string className, DateTime? startDate, DateTime? endDate)
        {
            if (string.IsNullOrEmpty(className))
            {
                ViewBag.Classes = await _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToListAsync();
                return View("SelectClassForReport");
            }

            // Default to current month if no dates provided
            startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            endDate ??= startDate.Value.AddMonths(1).AddDays(-1);

            var students = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Include(sp => sp.AttendanceRecords.Where(a => a.Date >= startDate && a.Date <= endDate))
                .Where(sp => sp.Class == className && sp.IsActive)
                .OrderBy(sp => sp.Student.LastName)
                .ToListAsync();

            var reportData = students.Select(student => new
            {
                Student = student,
                TotalDays = student.AttendanceRecords.Count,
                PresentDays = student.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Present),
                AbsentDays = student.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Absent),
                LateDays = student.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Late),
                AttendancePercentage = student.AttendanceRecords.Count > 0 
                    ? Math.Round((double)student.AttendanceRecords.Count(a => a.Status == AttendanceStatus.Present) / student.AttendanceRecords.Count * 100, 2) 
                    : 0
            }).ToList();

            ViewBag.ClassName = className;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;

            return View(reportData);
        }

        // GET: Attendance/Edit/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var attendance = await _context.Attendances
                .Include(a => a.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (attendance == null) return NotFound();

            ViewBag.AttendanceStatuses = Enum.GetValues<AttendanceStatus>();
            return View(attendance);
        }

        // POST: Attendance/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int id, Attendance attendance)
        {
            if (id != attendance.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    attendance.RecordedById = currentUser!.Id;
                    attendance.RecordedAt = DateTime.UtcNow;

                    _context.Update(attendance);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AttendanceExists(attendance.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            var attendanceWithStudent = await _context.Attendances
                .Include(a => a.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .FirstOrDefaultAsync(a => a.Id == id);

            ViewBag.AttendanceStatuses = Enum.GetValues<AttendanceStatus>();
            return View(attendanceWithStudent);
        }

        private bool AttendanceExists(int id)
        {
            return _context.Attendances.Any(e => e.Id == id);
        }
    }
}
