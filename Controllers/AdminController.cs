using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var stats = new
            {
                TotalUsers = await _context.Users.CountAsync(),
                TotalContent = await _context.Contents.CountAsync(),
                TotalQuizzes = await _context.Quizzes.CountAsync(),
                TotalResults = await _context.QuizResults.CountAsync()
            };
            return View(stats);
        }

        public async Task<IActionResult> Users()
        {
            var users = await _context.Users.ToListAsync();
            return View(users);
        }

        public async Task<IActionResult> Content()
        {
            var content = await _context.Contents
                .Include(c => c.UploadedBy)
                .OrderByDescending(c => c.UploadedAt)
                .ToListAsync();
            return View(content);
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
            }

            return RedirectToAction(nameof(Content));
        }

        public async Task<IActionResult> Quizzes()
        {
            var quizzes = await _context.Quizzes
                .Include(q => q.CreatedBy)
                .Include(q => q.Questions)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();
            return View(quizzes);
        }

        public IActionResult CreateQuiz()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateQuiz(Quiz quiz, List<Question> questions)
        {
            var user = await _userManager.GetUserAsync(User);
            quiz.CreatedById = user!.Id;

            _context.Quizzes.Add(quiz);
            await _context.SaveChangesAsync();

            foreach (var question in questions)
            {
                question.QuizId = quiz.Id;
                _context.Questions.Add(question);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Quizzes));
        }

        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Users));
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
