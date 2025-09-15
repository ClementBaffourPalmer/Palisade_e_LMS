using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// Assignments created by teachers for students
    /// </summary>
    public class Assignment
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        public string TeacherId { get; set; } = string.Empty;

        [Required]
        public AssignmentType Type { get; set; }

        public int MaxMarks { get; set; } = 100;

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime DueDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? StartDate { get; set; }

        public bool AllowLateSubmission { get; set; } = false;

        public int? LatePenaltyPercentage { get; set; } // Percentage deduction per day late

        [StringLength(500)]
        public string Instructions { get; set; } = string.Empty;

        [StringLength(200)]
        public string AttachmentPath { get; set; } = string.Empty; // Path to assignment files

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        [ForeignKey("TeacherId")]
        public virtual ApplicationUser Teacher { get; set; } = null!;

        public virtual ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
    }

    /// <summary>
    /// Student submissions for assignments
    /// </summary>
    public class AssignmentSubmission
    {
        public int Id { get; set; }

        [Required]
        public int AssignmentId { get; set; }

        [Required]
        public int StudentProfileId { get; set; }

        [StringLength(2000)]
        public string TextSubmission { get; set; } = string.Empty;

        [StringLength(500)]
        public string FilePath { get; set; } = string.Empty; // Path to uploaded files

        [StringLength(200)]
        public string FileName { get; set; } = string.Empty;

        public long FileSize { get; set; }

        [StringLength(100)]
        public string FileType { get; set; } = string.Empty;

        [Required]
        public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public bool IsLate { get; set; } = false;

        public int? MarksObtained { get; set; }

        [StringLength(1000)]
        public string TeacherFeedback { get; set; } = string.Empty;

        public DateTime? GradedAt { get; set; }

        [StringLength(50)]
        public string GradedById { get; set; } = string.Empty;

        public DateTime? LastModified { get; set; }

        // Navigation properties
        [ForeignKey("AssignmentId")]
        public virtual Assignment Assignment { get; set; } = null!;

        [ForeignKey("StudentProfileId")]
        public virtual StudentProfile StudentProfile { get; set; } = null!;

        [ForeignKey("GradedById")]
        public virtual ApplicationUser? GradedBy { get; set; }
    }

    /// <summary>
    /// Types of assignments
    /// </summary>
    public enum AssignmentType
    {
        Homework = 1,
        Project = 2,
        Essay = 3,
        Research = 4,
        Presentation = 5,
        LabWork = 6,
        GroupWork = 7,
        Individual = 8,
        Creative = 9,
        Other = 10
    }

    /// <summary>
    /// Status of assignment submissions
    /// </summary>
    public enum SubmissionStatus
    {
        Draft = 1,
        Submitted = 2,
        Graded = 3,
        Returned = 4,
        Resubmitted = 5,
        Late = 6,
        Missing = 7
    }
}
