using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// Parent/Guardian information and portal access
    /// </summary>
    public class ParentGuardian
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty; // Links to ApplicationUser

        [Required]
        [StringLength(100)]
        public string Relationship { get; set; } = string.Empty; // Father, Mother, Guardian, etc.

        [StringLength(100)]
        public string Occupation { get; set; } = string.Empty;

        [StringLength(200)]
        public string WorkAddress { get; set; } = string.Empty;

        [StringLength(20)]
        public string WorkPhone { get; set; } = string.Empty;

        [StringLength(20)]
        public string AlternatePhone { get; set; } = string.Empty;

        [StringLength(100)]
        public string EmergencyContact { get; set; } = string.Empty;

        [StringLength(20)]
        public string EmergencyPhone { get; set; } = string.Empty;

        public bool ReceiveNotifications { get; set; } = true;

        public bool ReceiveSMS { get; set; } = false;

        public bool ReceiveEmail { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        public virtual ICollection<ParentStudentRelation> StudentRelations { get; set; } = new List<ParentStudentRelation>();
        public virtual ICollection<ParentNotification> Notifications { get; set; } = new List<ParentNotification>();
        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
        public virtual ICollection<Message> ReceivedMessages { get; set; } = new List<Message>();
    }

    /// <summary>
    /// Links parents to their children (students)
    /// </summary>
    public class ParentStudentRelation
    {
        public int Id { get; set; }

        [Required]
        public int ParentId { get; set; }

        [Required]
        public int StudentProfileId { get; set; }

        [Required]
        [StringLength(50)]
        public string RelationshipType { get; set; } = string.Empty; // Primary, Secondary, Emergency

        public bool CanViewGrades { get; set; } = true;

        public bool CanViewAttendance { get; set; } = true;

        public bool CanReceiveReports { get; set; } = true;

        public bool IsEmergencyContact { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("ParentId")]
        public virtual ParentGuardian Parent { get; set; } = null!;

        [ForeignKey("StudentProfileId")]
        public virtual StudentProfile StudentProfile { get; set; } = null!;
    }

    /// <summary>
    /// Notifications sent to parents
    /// </summary>
    public class ParentNotification
    {
        public int Id { get; set; }

        [Required]
        public int ParentId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;

        [Required]
        public NotificationType Type { get; set; }

        public int? StudentProfileId { get; set; } // If notification is about specific student

        public bool IsRead { get; set; } = false;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReadAt { get; set; }

        [StringLength(200)]
        public string ActionUrl { get; set; } = string.Empty; // Link to relevant page

        // Navigation properties
        [ForeignKey("ParentId")]
        public virtual ParentGuardian Parent { get; set; } = null!;

        [ForeignKey("StudentProfileId")]
        public virtual StudentProfile? StudentProfile { get; set; }
    }

    /// <summary>
    /// Types of notifications for parents
    /// </summary>
    public enum NotificationType
    {
        General = 1,
        Attendance = 2,
        Grade = 3,
        Assignment = 4,
        Event = 5,
        Disciplinary = 6,
        Medical = 7,
        Fee = 8,
        Exam = 9,
        Announcement = 10
    }
}
