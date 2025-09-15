using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// Class schedules and timetable management
    /// </summary>
    public class Schedule
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        public string TeacherId { get; set; } = string.Empty;

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [StringLength(50)]
        public string Room { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string AcademicTerm { get; set; } = string.Empty; // e.g., "Term 1", "Term 2"

        [Required]
        [StringLength(20)]
        public string AcademicYear { get; set; } = string.Empty; // e.g., "2023/2024"

        public bool IsActive { get; set; } = true;

        [StringLength(200)]
        public string Notes { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("TeacherId")]
        public virtual ApplicationUser Teacher { get; set; } = null!;
    }

    /// <summary>
    /// Exam schedules and calendar events
    /// </summary>
    public class ExamSchedule
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        public string TeacherId { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime ExamDate { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [StringLength(50)]
        public string Room { get; set; } = string.Empty;

        [Required]
        public ExamType ExamType { get; set; }

        [StringLength(500)]
        public string Instructions { get; set; } = string.Empty;

        public int MaxMarks { get; set; } = 100;

        [Required]
        [StringLength(20)]
        public string AcademicTerm { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string AcademicYear { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("TeacherId")]
        public virtual ApplicationUser Teacher { get; set; } = null!;
    }

    /// <summary>
    /// School calendar events and announcements
    /// </summary>
    public class CalendarEvent
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? EndDate { get; set; }

        public bool IsAllDay { get; set; } = false;

        [Required]
        public EventType EventType { get; set; }

        [StringLength(100)]
        public string Location { get; set; } = string.Empty;

        [StringLength(100)]
        public string TargetAudience { get; set; } = string.Empty; // "All", "Primary", "JHS", specific class

        public bool IsPublic { get; set; } = true; // Visible to parents/students

        [Required]
        public string CreatedById { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("CreatedById")]
        public virtual ApplicationUser CreatedBy { get; set; } = null!;
    }

    /// <summary>
    /// Types of exams
    /// </summary>
    public enum ExamType
    {
        ClassTest = 1,
        MidTerm = 2,
        EndOfTerm = 3,
        Mock = 4,
        Final = 5,
        Assessment = 6
    }

    /// <summary>
    /// Types of calendar events
    /// </summary>
    public enum EventType
    {
        Holiday = 1,
        Exam = 2,
        Sports = 3,
        Cultural = 4,
        Meeting = 5,
        Workshop = 6,
        Excursion = 7,
        Graduation = 8,
        OpenDay = 9,
        PTA = 10,
        Other = 11
    }
}
