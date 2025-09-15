using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;
using System.Text;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for generating reports and analytics
    /// </summary>
    [Authorize(Roles = "Admin,Teacher")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReportsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Reports
        public IActionResult Index()
        {
            return View();
        }

        // GET: Reports/StudentPerformance
        public async Task<IActionResult> StudentPerformance(int? studentId, string academicYear, string term)
        {
            academicYear ??= DateTime.Now.Year + "/" + (DateTime.Now.Year + 1);
            term ??= "Term 1";

            var students = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Where(sp => sp.IsActive)
                .ToListAsync();

            if (studentId.HasValue)
            {
                students = students.Where(s => s.Id == studentId.Value).ToList();
            }

            var reportData = new List<object>();

            foreach (var student in students)
            {
                // Get quiz results
                var quizResults = await _context.QuizResults
                    .Include(qr => qr.Quiz)
                    .Where(qr => qr.StudentId == student.StudentId)
                    .ToListAsync();

                // Get assignment submissions
                var assignments = await _context.AssignmentSubmissions
                    .Include(asub => asub.Assignment)
                    .Where(asub => asub.StudentProfileId == student.Id && asub.Status == SubmissionStatus.Graded)
                    .ToListAsync();

                // Get attendance
                var attendanceRecords = await _context.Attendances
                    .Where(a => a.StudentProfileId == student.Id && 
                               a.Date >= DateTime.Now.AddMonths(-3))
                    .ToListAsync();

                var totalDays = attendanceRecords.Count;
                var presentDays = attendanceRecords.Count(a => a.Status == AttendanceStatus.Present);
                var attendancePercentage = totalDays > 0 ? (double)presentDays / totalDays * 100 : 0;

                var avgQuizScore = quizResults.Any() ? quizResults.Average(qr => qr.Percentage) : 0;
                var avgAssignmentScore = assignments.Any() ? 
                    assignments.Where(a => a.MarksObtained.HasValue)
                             .Average(a => (double)a.MarksObtained.Value / a.Assignment.MaxMarks * 100) : 0;

                reportData.Add(new
                {
                    Student = student,
                    QuizResults = quizResults,
                    Assignments = assignments,
                    AttendancePercentage = Math.Round(attendancePercentage, 2),
                    AverageQuizScore = Math.Round(avgQuizScore, 2),
                    AverageAssignmentScore = Math.Round(avgAssignmentScore, 2),
                    OverallGrade = CalculateOverallGrade(avgQuizScore, avgAssignmentScore, attendancePercentage)
                });
            }

            ViewBag.Students = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Where(sp => sp.IsActive)
                .Select(sp => new { sp.Id, FullName = sp.Student.FirstName + " " + sp.Student.LastName })
                .ToListAsync();
            ViewBag.SelectedStudentId = studentId;
            ViewBag.AcademicYear = academicYear;
            ViewBag.Term = term;

            return View(reportData);
        }

        // GET: Reports/AttendanceAnalytics
        public async Task<IActionResult> AttendanceAnalytics(string className, DateTime? startDate, DateTime? endDate)
        {
            startDate ??= DateTime.Now.AddMonths(-1);
            endDate ??= DateTime.Now;

            var query = _context.Attendances
                .Include(a => a.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .Where(a => a.Date >= startDate && a.Date <= endDate);

            if (!string.IsNullOrEmpty(className))
            {
                query = query.Where(a => a.StudentProfile.Class == className);
            }

            var attendanceData = await query.ToListAsync();

            // Calculate analytics
            var totalRecords = attendanceData.Count;
            var presentCount = attendanceData.Count(a => a.Status == AttendanceStatus.Present);
            var absentCount = attendanceData.Count(a => a.Status == AttendanceStatus.Absent);
            var lateCount = attendanceData.Count(a => a.Status == AttendanceStatus.Late);
            var excusedCount = attendanceData.Count(a => a.Status == AttendanceStatus.Excused);

            var overallAttendanceRate = totalRecords > 0 ? (double)presentCount / totalRecords * 100 : 0;

            // Daily attendance trends
            var dailyTrends = attendanceData
                .GroupBy(a => a.Date.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalStudents = g.Count(),
                    PresentStudents = g.Count(a => a.Status == AttendanceStatus.Present),
                    AttendanceRate = g.Count() > 0 ? (double)g.Count(a => a.Status == AttendanceStatus.Present) / g.Count() * 100 : 0
                })
                .OrderBy(x => x.Date)
                .ToList();

            // Class-wise attendance
            var classWiseData = attendanceData
                .GroupBy(a => a.StudentProfile.Class)
                .Select(g => new
                {
                    ClassName = g.Key,
                    TotalRecords = g.Count(),
                    PresentCount = g.Count(a => a.Status == AttendanceStatus.Present),
                    AttendanceRate = g.Count() > 0 ? (double)g.Count(a => a.Status == AttendanceStatus.Present) / g.Count() * 100 : 0
                })
                .OrderBy(x => x.ClassName)
                .ToList();

            // Student-wise attendance
            var studentWiseData = attendanceData
                .GroupBy(a => a.StudentProfile)
                .Select(g => new
                {
                    Student = g.Key,
                    TotalDays = g.Count(),
                    PresentDays = g.Count(a => a.Status == AttendanceStatus.Present),
                    AbsentDays = g.Count(a => a.Status == AttendanceStatus.Absent),
                    LateDays = g.Count(a => a.Status == AttendanceStatus.Late),
                    AttendanceRate = g.Count() > 0 ? (double)g.Count(a => a.Status == AttendanceStatus.Present) / g.Count() * 100 : 0
                })
                .OrderBy(x => x.Student.Student.LastName)
                .ToList();

            ViewBag.ClassName = className;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.TotalRecords = totalRecords;
            ViewBag.PresentCount = presentCount;
            ViewBag.AbsentCount = absentCount;
            ViewBag.LateCount = lateCount;
            ViewBag.ExcusedCount = excusedCount;
            ViewBag.OverallAttendanceRate = Math.Round(overallAttendanceRate, 2);
            ViewBag.DailyTrends = dailyTrends;
            ViewBag.ClassWiseData = classWiseData;
            ViewBag.Classes = await _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToListAsync();

            return View(studentWiseData);
        }

        // GET: Reports/AssignmentAnalytics
        public async Task<IActionResult> AssignmentAnalytics(int? assignmentId, string subject, string className)
        {
            var query = _context.Assignments
                .Include(a => a.Teacher)
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.StudentProfile)
                    .ThenInclude(sp => sp.Student)
                .AsQueryable();

            if (assignmentId.HasValue)
            {
                query = query.Where(a => a.Id == assignmentId.Value);
            }

            if (!string.IsNullOrEmpty(subject))
            {
                query = query.Where(a => a.Subject == subject);
            }

            if (!string.IsNullOrEmpty(className))
            {
                query = query.Where(a => a.ClassName == className);
            }

            var assignments = await query.ToListAsync();

            var analyticsData = assignments.Select(assignment => new
            {
                Assignment = assignment,
                TotalSubmissions = assignment.Submissions.Count,
                GradedSubmissions = assignment.Submissions.Count(s => s.Status == SubmissionStatus.Graded),
                LateSubmissions = assignment.Submissions.Count(s => s.IsLate),
                AverageScore = assignment.Submissions.Where(s => s.MarksObtained.HasValue)
                    .Select(s => (double)s.MarksObtained.Value / assignment.MaxMarks * 100)
                    .DefaultIfEmpty(0)
                    .Average(),
                HighestScore = assignment.Submissions.Where(s => s.MarksObtained.HasValue)
                    .Select(s => (double)s.MarksObtained.Value / assignment.MaxMarks * 100)
                    .DefaultIfEmpty(0)
                    .Max(),
                LowestScore = assignment.Submissions.Where(s => s.MarksObtained.HasValue)
                    .Select(s => (double)s.MarksObtained.Value / assignment.MaxMarks * 100)
                    .DefaultIfEmpty(0)
                    .Min(),
                GradeDistribution = assignment.Submissions.Where(s => s.MarksObtained.HasValue)
                    .GroupBy(s => GetGradeCategory((double)s.MarksObtained.Value / assignment.MaxMarks * 100))
                    .ToDictionary(g => g.Key, g => g.Count())
            }).ToList();

            ViewBag.AssignmentId = assignmentId;
            ViewBag.Subject = subject;
            ViewBag.ClassName = className;
            ViewBag.Assignments = await _context.Assignments
                .Select(a => new { a.Id, a.Title })
                .ToListAsync();
            ViewBag.Subjects = await _context.Assignments.Select(a => a.Subject).Distinct().ToListAsync();
            ViewBag.Classes = await _context.Assignments.Select(a => a.ClassName).Distinct().ToListAsync();

            return View(analyticsData);
        }

        // GET: Reports/ClassSummary
        public async Task<IActionResult> ClassSummary(string className, string academicYear)
        {
            if (string.IsNullOrEmpty(className))
            {
                ViewBag.Classes = await _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToListAsync();
                return View("SelectClass");
            }

            academicYear ??= DateTime.Now.Year + "/" + (DateTime.Now.Year + 1);

            var students = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Include(sp => sp.AttendanceRecords)
                .Include(sp => sp.AssignmentSubmissions)
                    .ThenInclude(asub => asub.Assignment)
                .Where(sp => sp.Class == className && sp.IsActive)
                .ToListAsync();

            var classData = new
            {
                ClassName = className,
                TotalStudents = students.Count,
                MaleStudents = students.Count(s => s.Gender == "Male"),
                FemaleStudents = students.Count(s => s.Gender == "Female"),
                AverageAge = students.Any() ? students.Average(s => (DateTime.Now - s.DateOfBirth).Days / 365.25) : 0,
                OverallAttendanceRate = CalculateClassAttendanceRate(students),
                AveragePerformance = CalculateClassPerformance(students),
                SubjectPerformance = CalculateSubjectPerformance(students),
                AttendanceTrends = CalculateAttendanceTrends(students),
                StudentSummaries = students.Select(s => new
                {
                    Student = s,
                    AttendanceRate = CalculateStudentAttendanceRate(s),
                    AverageGrade = CalculateStudentAverageGrade(s),
                    AssignmentsCompleted = s.AssignmentSubmissions.Count(asub => asub.Status == SubmissionStatus.Graded),
                    TotalAssignments = _context.Assignments.Count(a => a.ClassName == className)
                }).ToList()
            };

            ViewBag.AcademicYear = academicYear;
            return View(classData);
        }

        // GET: Reports/ExportStudentReport/5
        public async Task<IActionResult> ExportStudentReport(int id, string format = "pdf")
        {
            var student = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Include(sp => sp.AttendanceRecords)
                .Include(sp => sp.AssignmentSubmissions)
                    .ThenInclude(asub => asub.Assignment)
                .FirstOrDefaultAsync(sp => sp.Id == id);

            if (student == null) return NotFound();

            var quizResults = await _context.QuizResults
                .Include(qr => qr.Quiz)
                .Where(qr => qr.StudentId == student.StudentId)
                .ToListAsync();

            if (format.ToLower() == "csv")
            {
                return ExportToCsv(student, quizResults);
            }

            // For now, return a simple text report (PDF generation would require additional libraries)
            return ExportToText(student, quizResults);
        }

        private IActionResult ExportToCsv(StudentProfile student, List<QuizResult> quizResults)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Student Report");
            csv.AppendLine($"Name,{student.Student.FirstName} {student.Student.LastName}");
            csv.AppendLine($"Student Number,{student.StudentNumber}");
            csv.AppendLine($"Class,{student.Class}");
            csv.AppendLine($"Academic Level,{student.AcademicLevel}");
            csv.AppendLine("");
            csv.AppendLine("Quiz Results");
            csv.AppendLine("Quiz Title,Score,Total Points,Percentage,Date");

            foreach (var result in quizResults)
            {
                csv.AppendLine($"{result.Quiz.Title},{result.Score},{result.TotalPoints},{result.Percentage:F2}%,{result.CompletedAt:yyyy-MM-dd}");
            }

            csv.AppendLine("");
            csv.AppendLine("Assignment Submissions");
            csv.AppendLine("Assignment Title,Marks Obtained,Max Marks,Percentage,Status,Submitted Date");

            foreach (var submission in student.AssignmentSubmissions.Where(s => s.Status == SubmissionStatus.Graded))
            {
                var percentage = submission.MarksObtained.HasValue ? 
                    (double)submission.MarksObtained.Value / submission.Assignment.MaxMarks * 100 : 0;
                csv.AppendLine($"{submission.Assignment.Title},{submission.MarksObtained},{submission.Assignment.MaxMarks},{percentage:F2}%,{submission.Status},{submission.SubmittedAt:yyyy-MM-dd}");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"StudentReport_{student.StudentNumber}.csv");
        }

        private IActionResult ExportToText(StudentProfile student, List<QuizResult> quizResults)
        {
            var report = new StringBuilder();
            report.AppendLine("STUDENT PERFORMANCE REPORT");
            report.AppendLine("=" + new string('=', 50));
            report.AppendLine($"Student Name: {student.Student.FirstName} {student.Student.LastName}");
            report.AppendLine($"Student Number: {student.StudentNumber}");
            report.AppendLine($"Class: {student.Class}");
            report.AppendLine($"Academic Level: {student.AcademicLevel}");
            report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
            report.AppendLine("");

            // Quiz Results Summary
            if (quizResults.Any())
            {
                report.AppendLine("QUIZ RESULTS");
                report.AppendLine("-" + new string('-', 30));
                foreach (var result in quizResults.OrderByDescending(r => r.CompletedAt))
                {
                    report.AppendLine($"{result.Quiz.Title}: {result.Percentage:F1}% ({result.Score}/{result.TotalPoints}) - {result.CompletedAt:MMM dd, yyyy}");
                }
                report.AppendLine($"Average Quiz Score: {quizResults.Average(r => r.Percentage):F1}%");
                report.AppendLine("");
            }

            // Assignment Results
            var gradedAssignments = student.AssignmentSubmissions.Where(s => s.Status == SubmissionStatus.Graded).ToList();
            if (gradedAssignments.Any())
            {
                report.AppendLine("ASSIGNMENT RESULTS");
                report.AppendLine("-" + new string('-', 30));
                foreach (var submission in gradedAssignments.OrderByDescending(s => s.SubmittedAt))
                {
                    var percentage = submission.MarksObtained.HasValue ? 
                        (double)submission.MarksObtained.Value / submission.Assignment.MaxMarks * 100 : 0;
                    report.AppendLine($"{submission.Assignment.Title}: {percentage:F1}% ({submission.MarksObtained}/{submission.Assignment.MaxMarks}) - {submission.SubmittedAt:MMM dd, yyyy}");
                }
                
                var avgAssignment = gradedAssignments.Where(s => s.MarksObtained.HasValue)
                    .Average(s => (double)s.MarksObtained.Value / s.Assignment.MaxMarks * 100);
                report.AppendLine($"Average Assignment Score: {avgAssignment:F1}%");
                report.AppendLine("");
            }

            // Attendance Summary
            var recentAttendance = student.AttendanceRecords.Where(a => a.Date >= DateTime.Now.AddMonths(-3)).ToList();
            if (recentAttendance.Any())
            {
                var attendanceRate = (double)recentAttendance.Count(a => a.Status == AttendanceStatus.Present) / recentAttendance.Count * 100;
                report.AppendLine("ATTENDANCE SUMMARY (Last 3 Months)");
                report.AppendLine("-" + new string('-', 30));
                report.AppendLine($"Attendance Rate: {attendanceRate:F1}%");
                report.AppendLine($"Total Days: {recentAttendance.Count}");
                report.AppendLine($"Present: {recentAttendance.Count(a => a.Status == AttendanceStatus.Present)}");
                report.AppendLine($"Absent: {recentAttendance.Count(a => a.Status == AttendanceStatus.Absent)}");
                report.AppendLine($"Late: {recentAttendance.Count(a => a.Status == AttendanceStatus.Late)}");
            }

            var bytes = Encoding.UTF8.GetBytes(report.ToString());
            return File(bytes, "text/plain", $"StudentReport_{student.StudentNumber}.txt");
        }

        private string CalculateOverallGrade(double quizAvg, double assignmentAvg, double attendanceRate)
        {
            var overall = (quizAvg * 0.4) + (assignmentAvg * 0.4) + (attendanceRate * 0.2);
            return overall switch
            {
                >= 90 => "A+",
                >= 80 => "A",
                >= 70 => "B",
                >= 60 => "C",
                >= 50 => "D",
                _ => "F"
            };
        }

        private string GetGradeCategory(double percentage)
        {
            return percentage switch
            {
                >= 90 => "A",
                >= 80 => "B",
                >= 70 => "C",
                >= 60 => "D",
                _ => "F"
            };
        }

        private double CalculateClassAttendanceRate(List<StudentProfile> students)
        {
            var allAttendance = students.SelectMany(s => s.AttendanceRecords).ToList();
            if (!allAttendance.Any()) return 0;
            
            return (double)allAttendance.Count(a => a.Status == AttendanceStatus.Present) / allAttendance.Count * 100;
        }

        private double CalculateClassPerformance(List<StudentProfile> students)
        {
            var allSubmissions = students.SelectMany(s => s.AssignmentSubmissions)
                .Where(sub => sub.Status == SubmissionStatus.Graded && sub.MarksObtained.HasValue)
                .ToList();
            
            if (!allSubmissions.Any()) return 0;
            
            return allSubmissions.Average(sub => (double)sub.MarksObtained.Value / sub.Assignment.MaxMarks * 100);
        }

        private Dictionary<string, double> CalculateSubjectPerformance(List<StudentProfile> students)
        {
            return students.SelectMany(s => s.AssignmentSubmissions)
                .Where(sub => sub.Status == SubmissionStatus.Graded && sub.MarksObtained.HasValue)
                .GroupBy(sub => sub.Assignment.Subject)
                .ToDictionary(
                    g => g.Key,
                    g => g.Average(sub => (double)sub.MarksObtained.Value / sub.Assignment.MaxMarks * 100)
                );
        }

        private List<object> CalculateAttendanceTrends(List<StudentProfile> students)
        {
            return students.SelectMany(s => s.AttendanceRecords)
                .Where(a => a.Date >= DateTime.Now.AddMonths(-3))
                .GroupBy(a => a.Date.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    AttendanceRate = (double)g.Count(a => a.Status == AttendanceStatus.Present) / g.Count() * 100
                })
                .OrderBy(x => x.Date)
                .ToList<object>();
        }

        private double CalculateStudentAttendanceRate(StudentProfile student)
        {
            var recentAttendance = student.AttendanceRecords.Where(a => a.Date >= DateTime.Now.AddMonths(-3)).ToList();
            if (!recentAttendance.Any()) return 0;
            
            return (double)recentAttendance.Count(a => a.Status == AttendanceStatus.Present) / recentAttendance.Count * 100;
        }

        private double CalculateStudentAverageGrade(StudentProfile student)
        {
            var gradedSubmissions = student.AssignmentSubmissions
                .Where(sub => sub.Status == SubmissionStatus.Graded && sub.MarksObtained.HasValue)
                .ToList();
            
            if (!gradedSubmissions.Any()) return 0;
            
            return gradedSubmissions.Average(sub => (double)sub.MarksObtained.Value / sub.Assignment.MaxMarks * 100);
        }
    }
}
