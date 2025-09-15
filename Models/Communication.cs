using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// School announcements and notices
    /// </summary>
    public class Announcement
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(5000)]
        public string Content { get; set; } = string.Empty;

        [Required]
        public AnnouncementType Type { get; set; }

        [Required]
        public string TargetAudience { get; set; } = string.Empty; // "All", "Students", "Parents", "Teachers", specific classes

        public bool IsPinned { get; set; } = false;

        public bool IsUrgent { get; set; } = false;

        [DataType(DataType.DateTime)]
        public DateTime? ExpiryDate { get; set; }

        [StringLength(200)]
        public string AttachmentPath { get; set; } = string.Empty;

        [Required]
        public string CreatedById { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("CreatedById")]
        public virtual ApplicationUser CreatedBy { get; set; } = null!;

        public virtual ICollection<AnnouncementView> Views { get; set; } = new List<AnnouncementView>();
    }

    /// <summary>
    /// Tracks who has viewed announcements
    /// </summary>
    public class AnnouncementView
    {
        public int Id { get; set; }

        [Required]
        public int AnnouncementId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public DateTime ViewedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("AnnouncementId")]
        public virtual Announcement Announcement { get; set; } = null!;

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;
    }

    /// <summary>
    /// Direct messaging between users
    /// </summary>
    public class Message
    {
        public int Id { get; set; }

        [Required]
        public string SenderId { get; set; } = string.Empty;

        [Required]
        public string ReceiverId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Content { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReadAt { get; set; }

        public int? ParentMessageId { get; set; } // For reply threading

        [StringLength(200)]
        public string AttachmentPath { get; set; } = string.Empty;

        public bool IsDeleted { get; set; } = false;

        // Navigation properties
        [ForeignKey("SenderId")]
        public virtual ApplicationUser Sender { get; set; } = null!;

        [ForeignKey("ReceiverId")]
        public virtual ApplicationUser Receiver { get; set; } = null!;

        [ForeignKey("ParentMessageId")]
        public virtual Message? ParentMessage { get; set; }

        public virtual ICollection<Message> Replies { get; set; } = new List<Message>();
    }

    /// <summary>
    /// Discussion forums for subjects and topics
    /// </summary>
    public class Forum
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Subject { get; set; } = string.Empty;

        [StringLength(100)]
        public string ClassName { get; set; } = string.Empty; // Empty means all classes

        [Required]
        public string CreatedById { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public bool IsModerated { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("CreatedById")]
        public virtual ApplicationUser CreatedBy { get; set; } = null!;

        public virtual ICollection<ForumPost> Posts { get; set; } = new List<ForumPost>();
    }

    /// <summary>
    /// Posts in discussion forums
    /// </summary>
    public class ForumPost
    {
        public int Id { get; set; }

        [Required]
        public int ForumId { get; set; }

        [Required]
        public string AuthorId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Content { get; set; } = string.Empty;

        public int? ParentPostId { get; set; } // For replies

        public bool IsApproved { get; set; } = false;

        public bool IsPinned { get; set; } = false;

        [StringLength(200)]
        public string AttachmentPath { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        [ForeignKey("ForumId")]
        public virtual Forum Forum { get; set; } = null!;

        [ForeignKey("AuthorId")]
        public virtual ApplicationUser Author { get; set; } = null!;

        [ForeignKey("ParentPostId")]
        public virtual ForumPost? ParentPost { get; set; }

        public virtual ICollection<ForumPost> Replies { get; set; } = new List<ForumPost>();
    }

    /// <summary>
    /// Types of announcements
    /// </summary>
    public enum AnnouncementType
    {
        General = 1,
        Academic = 2,
        Event = 3,
        Holiday = 4,
        Emergency = 5,
        Fee = 6,
        Exam = 7,
        Sports = 8,
        Cultural = 9,
        Administrative = 10
    }
}
