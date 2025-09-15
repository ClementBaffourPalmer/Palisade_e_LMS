using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Palisade_e_LMS.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ICollection<Content> UploadedContent { get; set; } = new List<Content>();
        public virtual ICollection<Quiz> CreatedQuizzes { get; set; } = new List<Quiz>();
        public virtual ICollection<QuizResult> QuizResults { get; set; } = new List<QuizResult>();
        
        // Student Management
        public virtual ICollection<StudentProfile> StudentProfiles { get; set; } = new List<StudentProfile>();
        public virtual ICollection<Attendance> AttendanceRecords { get; set; } = new List<Attendance>();
        public virtual ICollection<ClassPromotion> ClassPromotions { get; set; } = new List<ClassPromotion>();
        
        // Parent/Guardian
        public virtual ICollection<ParentGuardian> ParentGuardians { get; set; } = new List<ParentGuardian>();
        public virtual ICollection<ParentNotification> ParentNotifications { get; set; } = new List<ParentNotification>();
        
        // Assignments
        public virtual ICollection<Assignment> CreatedAssignments { get; set; } = new List<Assignment>();
        public virtual ICollection<AssignmentSubmission> AssignmentSubmissions { get; set; } = new List<AssignmentSubmission>();
        
        // Schedules
        public virtual ICollection<Schedule> CreatedSchedules { get; set; } = new List<Schedule>();
        public virtual ICollection<ExamSchedule> CreatedExamSchedules { get; set; } = new List<ExamSchedule>();
        
        // Communication
        public virtual ICollection<Announcement> CreatedAnnouncements { get; set; } = new List<Announcement>();
        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
        public virtual ICollection<Message> ReceivedMessages { get; set; } = new List<Message>();
        public virtual ICollection<Forum> CreatedForums { get; set; } = new List<Forum>();
        public virtual ICollection<ForumPost> ForumPosts { get; set; } = new List<ForumPost>();
        
    }

    public enum UserRole
    {
        Admin = 1,
        Teacher = 2,
        Student = 3,
        Parent = 4
    }
}
