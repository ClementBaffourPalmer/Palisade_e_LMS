using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;
using Microsoft.AspNetCore.Authorization;

namespace Palisade_e_LMS.Controllers
{
    [Authorize]
    public class VirtualClassroomController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VirtualClassroomController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: VirtualClassroom
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            IQueryable<VirtualClassroom> classroomsQuery = _context.VirtualClassrooms
                .Include(vc => vc.Teacher)
                .Include(vc => vc.Participants);

            if (currentUser?.Role == UserRole.Teacher)
            {
                classroomsQuery = classroomsQuery.Where(vc => vc.TeacherId == currentUser.Id);
            }
            else if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                if (studentProfile != null)
                {
                    classroomsQuery = classroomsQuery.Where(vc => vc.ClassName == studentProfile.Class);
                }
            }

            var classrooms = await classroomsQuery
                .OrderBy(vc => vc.ScheduledDate)
                .ToListAsync();

            return View(classrooms);
        }

        // GET: VirtualClassroom/Create
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.Classes = await GetAvailableClasses(currentUser);
            return View();
        }

        // POST: VirtualClassroom/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(VirtualClassroom virtualClassroom)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            
            if (ModelState.IsValid)
            {
                virtualClassroom.TeacherId = currentUser!.Id;
                virtualClassroom.CreatedAt = DateTime.UtcNow;
                virtualClassroom.MeetingId = GenerateMeetingId();
                virtualClassroom.Passcode = GeneratePasscode();
                virtualClassroom.MeetingLink = GenerateMeetingLink(virtualClassroom.Platform, virtualClassroom.MeetingId);

                _context.VirtualClassrooms.Add(virtualClassroom);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Virtual classroom created successfully!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Classes = await GetAvailableClasses(currentUser);
            return View(virtualClassroom);
        }

        // GET: VirtualClassroom/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var virtualClassroom = await _context.VirtualClassrooms
                .Include(vc => vc.Teacher)
                .Include(vc => vc.Participants)
                    .ThenInclude(p => p.Student)
                .FirstOrDefaultAsync(vc => vc.Id == id);

            if (virtualClassroom == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            
            // Check access permissions
            if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                if (studentProfile?.Class != virtualClassroom.ClassName)
                {
                    return Forbid();
                }
            }
            else if (currentUser?.Role == UserRole.Teacher && virtualClassroom.TeacherId != currentUser.Id)
            {
                return Forbid();
            }

            return View(virtualClassroom);
        }

        // POST: VirtualClassroom/Join/5
        [HttpPost]
        public async Task<IActionResult> Join(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var virtualClassroom = await _context.VirtualClassrooms
                .FirstOrDefaultAsync(vc => vc.Id == id);

            if (virtualClassroom == null || currentUser?.Role != UserRole.Student)
            {
                return NotFound();
            }

            // Check if student is already a participant
            var existingParticipant = await _context.Set<VirtualClassroomParticipant>()
                .FirstOrDefaultAsync(p => p.VirtualClassroomId == id && p.StudentId == currentUser.Id);

            if (existingParticipant == null)
            {
                var participant = new VirtualClassroomParticipant
                {
                    VirtualClassroomId = id,
                    StudentId = currentUser.Id,
                    JoinedAt = DateTime.UtcNow,
                    IsPresent = true
                };

                _context.Set<VirtualClassroomParticipant>().Add(participant);
                await _context.SaveChangesAsync();
            }
            else
            {
                existingParticipant.JoinedAt = DateTime.UtcNow;
                existingParticipant.IsPresent = true;
                existingParticipant.LeftAt = null;
                await _context.SaveChangesAsync();
            }

            // Redirect to meeting link
            return Redirect(virtualClassroom.MeetingLink);
        }

        // POST: VirtualClassroom/StartClass/5
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> StartClass(int id)
        {
            var virtualClassroom = await _context.VirtualClassrooms
                .FirstOrDefaultAsync(vc => vc.Id == id);

            if (virtualClassroom == null)
            {
                return NotFound();
            }

            virtualClassroom.Status = "Active";
            virtualClassroom.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Redirect(virtualClassroom.MeetingLink);
        }

        // POST: VirtualClassroom/EndClass/5
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> EndClass(int id)
        {
            var virtualClassroom = await _context.VirtualClassrooms
                .FirstOrDefaultAsync(vc => vc.Id == id);

            if (virtualClassroom == null)
            {
                return NotFound();
            }

            virtualClassroom.Status = "Completed";
            virtualClassroom.UpdatedAt = DateTime.UtcNow;

            // Mark all participants as left
            var participants = await _context.Set<VirtualClassroomParticipant>()
                .Where(p => p.VirtualClassroomId == id && p.LeftAt == null)
                .ToListAsync();

            foreach (var participant in participants)
            {
                participant.LeftAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Virtual classroom session ended successfully!";
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<List<string>> GetAvailableClasses(ApplicationUser? user)
        {
            if (user?.Role == UserRole.Admin)
            {
                return await _context.StudentProfiles
                    .Select(sp => sp.Class)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync();
            }
            else if (user?.Role == UserRole.Teacher)
            {
                return await _context.Schedules
                    .Where(s => s.TeacherId == user.Id)
                    .Select(s => s.ClassName)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync();
            }

            return new List<string>();
        }

        private string GenerateMeetingId()
        {
            return DateTime.Now.Ticks.ToString().Substring(8);
        }

        private string GeneratePasscode()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
        }

        private string GenerateMeetingLink(string platform, string meetingId)
        {
            return platform.ToLower() switch
            {
                "zoom" => $"https://zoom.us/j/{meetingId}",
                "teams" => $"https://teams.microsoft.com/l/meetup-join/{meetingId}",
                "meet" => $"https://meet.google.com/{meetingId}",
                "jitsi" => $"https://meet.jit.si/{meetingId}",
                _ => $"https://meet.jit.si/{meetingId}"
            };
        }
    }
}
