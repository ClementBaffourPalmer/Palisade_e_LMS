using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Data;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Controllers
{
    /// <summary>
    /// Controller for managing school announcements and communications
    /// </summary>
    [Authorize]
    public class AnnouncementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public AnnouncementController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // GET: Announcement
        public async Task<IActionResult> Index(string typeFilter, string audienceFilter, bool showExpired = false)
        {
            var query = _context.Announcements
                .Include(a => a.CreatedBy)
                .Where(a => a.IsActive)
                .AsQueryable();

            if (!showExpired)
            {
                query = query.Where(a => a.ExpiryDate == null || a.ExpiryDate > DateTime.UtcNow);
            }

            if (!string.IsNullOrEmpty(typeFilter) && Enum.TryParse<AnnouncementType>(typeFilter, out var type))
            {
                query = query.Where(a => a.Type == type);
            }

            if (!string.IsNullOrEmpty(audienceFilter))
            {
                query = query.Where(a => a.TargetAudience.Contains(audienceFilter));
            }

            // Filter based on user role and target audience
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Student)
            {
                var studentProfile = await _context.StudentProfiles
                    .FirstOrDefaultAsync(sp => sp.StudentId == currentUser.Id);
                
                query = query.Where(a => a.TargetAudience == "All" || 
                                        a.TargetAudience.Contains("Students") ||
                                        (studentProfile != null && a.TargetAudience.Contains(studentProfile.Class)));
            }
            else if (currentUser?.Role == UserRole.Parent)
            {
                query = query.Where(a => a.TargetAudience == "All" || a.TargetAudience.Contains("Parents"));
            }
            else if (currentUser?.Role == UserRole.Teacher)
            {
                query = query.Where(a => a.TargetAudience == "All" || a.TargetAudience.Contains("Teachers"));
            }

            ViewBag.TypeFilter = typeFilter;
            ViewBag.AudienceFilter = audienceFilter;
            ViewBag.ShowExpired = showExpired;
            ViewBag.AnnouncementTypes = Enum.GetValues<AnnouncementType>();

            var announcements = await query
                .OrderByDescending(a => a.IsPinned)
                .ThenByDescending(a => a.IsUrgent)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            // Mark announcements as viewed
            if (currentUser != null)
            {
                await MarkAnnouncementsAsViewed(announcements.Select(a => a.Id).ToList(), currentUser.Id);
            }

            return View(announcements);
        }

        // GET: Announcement/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var announcement = await _context.Announcements
                .Include(a => a.CreatedBy)
                .Include(a => a.Views)
                    .ThenInclude(v => v.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (announcement == null) return NotFound();

            // Mark as viewed
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null)
            {
                await MarkAnnouncementAsViewed(announcement.Id, currentUser.Id);
            }

            return View(announcement);
        }

        // GET: Announcement/Create
        [Authorize(Roles = "Admin,Teacher")]
        public IActionResult Create()
        {
            ViewBag.AnnouncementTypes = Enum.GetValues<AnnouncementType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View();
        }

        // POST: Announcement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(Announcement announcement, IFormFile? attachmentFile)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                announcement.CreatedById = currentUser!.Id;

                // Handle file upload
                if (attachmentFile != null && attachmentFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "announcements");
                    Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + attachmentFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await attachmentFile.CopyToAsync(fileStream);
                    }

                    announcement.AttachmentPath = Path.Combine("uploads", "announcements", uniqueFileName);
                }

                _context.Add(announcement);
                await _context.SaveChangesAsync();

                // Send notifications to parents if applicable
                if (announcement.TargetAudience.Contains("Parents") || announcement.TargetAudience == "All")
                {
                    await SendParentNotifications(announcement);
                }

                return RedirectToAction(nameof(Index));
            }

            ViewBag.AnnouncementTypes = Enum.GetValues<AnnouncementType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View(announcement);
        }

        // GET: Announcement/Edit/5
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && announcement.CreatedById != currentUser.Id)
            {
                return Forbid();
            }

            ViewBag.AnnouncementTypes = Enum.GetValues<AnnouncementType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View(announcement);
        }

        // POST: Announcement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int id, Announcement announcement, IFormFile? attachmentFile)
        {
            if (id != announcement.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser?.Role == UserRole.Teacher && announcement.CreatedById != currentUser.Id)
                    {
                        return Forbid();
                    }

                    announcement.UpdatedAt = DateTime.UtcNow;

                    // Handle file upload
                    if (attachmentFile != null && attachmentFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "announcements");
                        Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = Guid.NewGuid().ToString() + "_" + attachmentFile.FileName;
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await attachmentFile.CopyToAsync(fileStream);
                        }

                        announcement.AttachmentPath = Path.Combine("uploads", "announcements", uniqueFileName);
                    }

                    _context.Update(announcement);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AnnouncementExists(announcement.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.AnnouncementTypes = Enum.GetValues<AnnouncementType>();
            ViewBag.Classes = _context.StudentProfiles.Select(sp => sp.Class).Distinct().ToList();
            return View(announcement);
        }

        // POST: Announcement/TogglePin/5
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> TogglePin(int id)
        {
            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && announcement.CreatedById != currentUser.Id)
            {
                return Forbid();
            }

            announcement.IsPinned = !announcement.IsPinned;
            await _context.SaveChangesAsync();

            return Json(new { success = true, isPinned = announcement.IsPinned });
        }

        // POST: Announcement/Delete/5
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Delete(int id)
        {
            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Role == UserRole.Teacher && announcement.CreatedById != currentUser.Id)
            {
                return Forbid();
            }

            announcement.IsActive = false; // Soft delete
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        private async Task MarkAnnouncementAsViewed(int announcementId, string userId)
        {
            var existingView = await _context.AnnouncementViews
                .FirstOrDefaultAsync(av => av.AnnouncementId == announcementId && av.UserId == userId);

            if (existingView == null)
            {
                var view = new AnnouncementView
                {
                    AnnouncementId = announcementId,
                    UserId = userId
                };

                _context.AnnouncementViews.Add(view);
                await _context.SaveChangesAsync();
            }
        }

        private async Task MarkAnnouncementsAsViewed(List<int> announcementIds, string userId)
        {
            var existingViews = await _context.AnnouncementViews
                .Where(av => announcementIds.Contains(av.AnnouncementId) && av.UserId == userId)
                .Select(av => av.AnnouncementId)
                .ToListAsync();

            var newViews = announcementIds.Except(existingViews).Select(id => new AnnouncementView
            {
                AnnouncementId = id,
                UserId = userId
            }).ToList();

            if (newViews.Any())
            {
                _context.AnnouncementViews.AddRange(newViews);
                await _context.SaveChangesAsync();
            }
        }

        private async Task SendParentNotifications(Announcement announcement)
        {
            var parents = await _context.ParentGuardians
                .Where(pg => pg.ReceiveNotifications && pg.IsActive)
                .ToListAsync();

            var notifications = parents.Select(parent => new ParentNotification
            {
                ParentId = parent.Id,
                Title = announcement.Title,
                Message = announcement.Content.Length > 500 
                    ? announcement.Content.Substring(0, 500) + "..." 
                    : announcement.Content,
                Type = NotificationType.Announcement,
                ActionUrl = $"/Announcement/Details/{announcement.Id}"
            }).ToList();

            _context.ParentNotifications.AddRange(notifications);
            await _context.SaveChangesAsync();
        }

        private bool AnnouncementExists(int id)
        {
            return _context.Announcements.Any(e => e.Id == id);
        }
    }
}
