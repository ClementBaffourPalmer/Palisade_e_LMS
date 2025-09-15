using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    [Authorize(Roles = "Student,Admin")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var stats = new
            {
                AvailableContent = await _context.Contents.CountAsync(),
                AvailableQuizzes = await _context.Quizzes.Where(q => q.IsActive).CountAsync(),
                CompletedQuizzes = await _context.QuizResults.Where(r => r.StudentId == user!.Id).CountAsync(),
                AverageScore = await _context.QuizResults
                    .Where(r => r.StudentId == user!.Id && r.TotalPoints > 0)
                    .AverageAsync(r => (double?)r.Score / r.TotalPoints * 100) ?? 0
            };
            return View(stats);
        }

        public async Task<IActionResult> Content()
        {
            var content = await _context.Contents
                .Include(c => c.UploadedBy)
                .OrderByDescending(c => c.UploadedAt)
                .ToListAsync();
            return View(content);
        }

        public async Task<IActionResult> DownloadContent(int id)
        {
            var content = await _context.Contents.FindAsync(id);
            if (content == null)
                return NotFound();

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", content.FilePath.TrimStart('/'));
            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, content.ContentType, content.FileName);
        }

        public async Task<IActionResult> Quizzes()
        {
            var user = await _userManager.GetUserAsync(User);
            var quizzes = await _context.Quizzes
                .Where(q => q.IsActive)
                .Include(q => q.CreatedBy)
                .Include(q => q.Questions)
                .Select(q => new
                {
                    Quiz = q,
                    IsCompleted = _context.QuizResults.Any(r => r.QuizId == q.Id && r.StudentId == user!.Id),
                    LastResult = _context.QuizResults
                        .Where(r => r.QuizId == q.Id && r.StudentId == user!.Id)
                        .OrderByDescending(r => r.CompletedAt)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return View(quizzes);
        }

        public async Task<IActionResult> TakeQuiz(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .ThenInclude(q => q.Answers)
                .FirstOrDefaultAsync(q => q.Id == id && q.IsActive);

            if (quiz == null)
                return NotFound();

            // Check if already completed
            var existingResult = await _context.QuizResults
                .FirstOrDefaultAsync(r => r.QuizId == id && r.StudentId == user!.Id);

            ViewBag.IsRetake = existingResult != null;
            ViewBag.StartTime = DateTime.Now;

            return View(quiz);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitQuiz(int quizId, Dictionary<int, string> answers, DateTime startTime)
        {
            var user = await _userManager.GetUserAsync(User);
            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .ThenInclude(q => q.Answers)
                .FirstOrDefaultAsync(q => q.Id == quizId);

            if (quiz == null)
                return NotFound();

            // Validate time limit
            var timeTaken = DateTime.Now - startTime;
            var timeLimit = TimeSpan.FromMinutes(quiz.TimeLimit);
            
            // If time exceeded by more than 30 seconds, consider it invalid (accounting for network delays)
            if (timeTaken > timeLimit.Add(TimeSpan.FromSeconds(30)))
            {
                TempData["Error"] = "Quiz submission time exceeded. Please contact your instructor.";
                return RedirectToAction("Quizzes");
            }

            var totalPoints = quiz.Questions.Sum(q => q.Points);
            var score = 0;
            var correctAnswers = 0;

            // Check if user already has a result for this quiz
            var existingResult = await _context.QuizResults
                .FirstOrDefaultAsync(r => r.QuizId == quizId && r.StudentId == user!.Id);

            QuizResult quizResult;
            
            if (existingResult != null)
            {
                // This is a retake - update existing result
                quizResult = existingResult;
                quizResult.TimeTaken = timeTaken;
                quizResult.CompletedAt = DateTime.Now;
                
                // Note: Simplified quiz system - detailed answer tracking removed
            }
            else
            {
                // New attempt
                quizResult = new QuizResult
                {
                    QuizId = quizId,
                    StudentId = user!.Id,
                    TimeTaken = timeTaken,
                    TotalPoints = totalPoints,
                    CompletedAt = DateTime.Now
                };
                _context.QuizResults.Add(quizResult);
            }

            await _context.SaveChangesAsync(); // Save to get the ID

            // Process each question for scoring
            foreach (var question in quiz.Questions)
            {
                var answerText = answers.TryGetValue(question.Id, out var userAnswer) ? userAnswer : "";

                if (!string.IsNullOrEmpty(answerText))
                {
                    switch (question.Type)
                    {
                        case QuestionType.MultipleChoice:
                            if (int.TryParse(answerText, out var selectedAnswerId))
                            {
                                var correctAnswer = question.Answers.FirstOrDefault(a => a.IsCorrect);
                                if (correctAnswer != null && selectedAnswerId == correctAnswer.Id)
                                {
                                    score += question.Points;
                                    correctAnswers++;
                                }
                            }
                            break;

                        case QuestionType.TrueFalse:
                            var correctTrueFalse = question.Answers.FirstOrDefault(a => a.IsCorrect);
                            if (correctTrueFalse != null && 
                                string.Equals(answerText, correctTrueFalse.Text, StringComparison.OrdinalIgnoreCase))
                            {
                                score += question.Points;
                                correctAnswers++;
                            }
                            break;

                        case QuestionType.ShortAnswer:
                            // For short answer, just check if something was provided
                            if (!string.IsNullOrWhiteSpace(answerText))
                            {
                                score += question.Points;
                                correctAnswers++;
                            }
                            break;
                    }
                }
            }

            // Update quiz result with final score
            quizResult.Score = score;
            await _context.SaveChangesAsync();

            // Set success message
            var percentage = totalPoints > 0 ? Math.Round((double)score / totalPoints * 100, 1) : 0;
            TempData["Success"] = $"Quiz submitted successfully! You scored {score}/{totalPoints} points ({percentage}%).";

            return RedirectToAction("QuizResult", new { id = quizResult.Id });
        }

        public async Task<IActionResult> QuizResult(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var result = await _context.QuizResults
                .Include(r => r.Quiz)
                .ThenInclude(q => q.Questions)
                .ThenInclude(q => q.Answers)
                .FirstOrDefaultAsync(r => r.Id == id && r.StudentId == user!.Id);

            if (result == null)
                return NotFound();

            return View(result);
        }

        public async Task<IActionResult> MyResults()
        {
            var user = await _userManager.GetUserAsync(User);
            var results = await _context.QuizResults
                .Where(r => r.StudentId == user!.Id)
                .Include(r => r.Quiz)
                .OrderByDescending(r => r.CompletedAt)
                .ToListAsync();

            return View(results);
        }

        // GET: Student/MyProfile
        public async Task<IActionResult> MyProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var studentProfile = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .Include(sp => sp.AttendanceRecords.OrderByDescending(a => a.Date).Take(10))
                .Include(sp => sp.PromotionHistory.OrderByDescending(p => p.PromotionDate))
                .Include(sp => sp.ParentRelations)
                    .ThenInclude(pr => pr.Parent)
                    .ThenInclude(p => p.User)
                .Include(sp => sp.AssignmentSubmissions.OrderByDescending(a => a.SubmittedAt).Take(5))
                    .ThenInclude(asub => asub.Assignment)
                .FirstOrDefaultAsync(sp => sp.StudentId == user!.Id);

            if (studentProfile == null)
            {
                // Create a basic profile if it doesn't exist
                studentProfile = new StudentProfile
                {
                    StudentId = user!.Id,
                    Student = user,
                    StudentNumber = await GenerateStudentNumber(),
                    Class = "Not Assigned",
                    AcademicLevel = AcademicLevel.Primary1,
                    EnrollmentDate = DateTime.UtcNow,
                    IsActive = true
                };
                _context.StudentProfiles.Add(studentProfile);
                await _context.SaveChangesAsync();
            }

            return View(studentProfile);
        }

        // GET: Student/EditProfile
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var studentProfile = await _context.StudentProfiles
                .Include(sp => sp.Student)
                .FirstOrDefaultAsync(sp => sp.StudentId == user!.Id);

            if (studentProfile == null)
            {
                return RedirectToAction("MyProfile");
            }

            return View(studentProfile);
        }

        // POST: Student/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(StudentProfile model)
        {
            var user = await _userManager.GetUserAsync(User);
            var studentProfile = await _context.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.StudentId == user!.Id);

            if (studentProfile == null)
            {
                return NotFound();
            }

            // Only allow students to edit certain fields
            studentProfile.DateOfBirth = model.DateOfBirth;
            studentProfile.Gender = model.Gender;
            studentProfile.Address = model.Address;
            studentProfile.PhoneNumber = model.PhoneNumber;
            studentProfile.EmergencyContact = model.EmergencyContact;
            studentProfile.EmergencyPhone = model.EmergencyPhone;
            studentProfile.MedicalInfo = model.MedicalInfo;

            try
            {
                _context.Update(studentProfile);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Profile updated successfully!";
                return RedirectToAction("MyProfile");
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "An error occurred while updating your profile. Please try again.";
                return View(studentProfile);
            }
        }

        // GET: Student/MySchedule
        public async Task<IActionResult> MySchedule()
        {
            var user = await _userManager.GetUserAsync(User);
            var studentProfile = await _context.StudentProfiles
                .FirstOrDefaultAsync(sp => sp.StudentId == user!.Id);

            if (studentProfile == null || string.IsNullOrEmpty(studentProfile.Class))
            {
                ViewBag.Message = "No class assigned. Please contact the administration.";
                return View(new List<Schedule>());
            }

            var schedules = await _context.Schedules
                .Include(s => s.Teacher)
                .Where(s => s.ClassName == studentProfile.Class && s.IsActive)
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            // Group by day of week for timetable display
            var timetableData = schedules.GroupBy(s => s.DayOfWeek)
                .ToDictionary(g => g.Key, g => g.OrderBy(s => s.StartTime).ToList());

            ViewBag.ClassName = studentProfile.Class;
            ViewBag.TimetableData = timetableData;
            ViewBag.StudentProfile = studentProfile;

            return View(schedules);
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
