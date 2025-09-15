using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    [Authorize(Roles = "Teacher,Admin")]
    public class TeacherController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public TeacherController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var myContent = await _context.Contents
                .Where(c => c.UploadedById == user!.Id)
                .CountAsync();
            var myQuizzes = await _context.Quizzes
                .Where(q => q.CreatedById == user!.Id)
                .CountAsync();

            var stats = new
            {
                MyContent = myContent,
                MyQuizzes = myQuizzes,
                TotalStudents = await _context.Users.Where(u => u.Role == UserRole.Student).CountAsync()
            };
            return View(stats);
        }

        public async Task<IActionResult> Content()
        {
            var user = await _userManager.GetUserAsync(User);
            var content = await _context.Contents
                .Where(c => c.UploadedById == user!.Id)
                .OrderByDescending(c => c.UploadedAt)
                .ToListAsync();
            return View(content);
        }

        public IActionResult UploadContent()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> UploadContent(IFormFile file, string title, string description)
        {
            if (file != null && file.Length > 0)
            {
                var user = await _userManager.GetUserAsync(User);
                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsPath);

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                var filePath = Path.Combine(uploadsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var content = new Content
                {
                    Title = title,
                    Description = description,
                    FileName = file.FileName,
                    FilePath = $"/uploads/{fileName}",
                    FileSize = file.Length,
                    ContentType = file.ContentType,
                    UploadedById = user!.Id
                };

                _context.Contents.Add(content);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Content uploaded successfully!";
            }
            else
            {
                TempData["Error"] = "Please select a file to upload.";
            }

            return RedirectToAction(nameof(Content));
        }

        public async Task<IActionResult> Quizzes()
        {
            var user = await _userManager.GetUserAsync(User);
            var quizzes = await _context.Quizzes
                .Where(q => q.CreatedById == user!.Id)
                .Include(q => q.Questions)
                .ThenInclude(q => q.Answers)
                .Include(q => q.Results)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();
            return View(quizzes);
        }

        public IActionResult CreateQuiz()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateQuiz(string title, string description, int timeLimit)
        {
            var user = await _userManager.GetUserAsync(User);
            
            var quiz = new Quiz
            {
                Title = title,
                Description = description,
                TimeLimit = timeLimit,
                CreatedById = user!.Id
            };

            _context.Quizzes.Add(quiz);
            await _context.SaveChangesAsync();

            return RedirectToAction("EditQuiz", new { id = quiz.Id });
        }

        public async Task<IActionResult> EditQuiz(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .ThenInclude(q => q.Answers)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null)
                return NotFound();

            return View(quiz);
        }

        [HttpPost]
        public async Task<IActionResult> AddQuestion(int quizId, string questionText, int points, QuestionType type)
        {
            var question = new Question
            {
                QuizId = quizId,
                Text = questionText,
                Points = points,
                Type = type
            };

            _context.Questions.Add(question);
            await _context.SaveChangesAsync();

            return RedirectToAction("EditQuiz", new { id = quizId });
        }

        [HttpPost]
        public async Task<IActionResult> AddAnswer(int questionId, string answerText, bool isCorrect)
        {
            var question = await _context.Questions.FindAsync(questionId);
            if (question == null)
                return NotFound();

            var answer = new Answer
            {
                QuestionId = questionId,
                Text = answerText,
                IsCorrect = isCorrect
            };

            _context.Answers.Add(answer);
            await _context.SaveChangesAsync();

            return RedirectToAction("EditQuiz", new { id = question.QuizId });
        }

        public async Task<IActionResult> QuizResults(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Results)
                .ThenInclude(r => r.Student)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null)
                return NotFound();

            return View(quiz);
        }

        public async Task<IActionResult> DeleteContent(int id)
        {
            var content = await _context.Contents.FindAsync(id);
            if (content != null)
            {
                var filePath = Path.Combine(_environment.WebRootPath, content.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
                _context.Contents.Remove(content);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Content));
        }
    }
}
