using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// Daily attendance tracking for students
    /// </summary>
    public class Attendance
    {
        public int Id { get; set; }

        [Required]
        public int StudentProfileId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Required]
        public AttendanceStatus Status { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? TimeIn { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? TimeOut { get; set; }

        [StringLength(200)]
        public string Remarks { get; set; } = string.Empty; // Late reason, early dismissal, etc.

        [Required]
        public string RecordedById { get; set; } = string.Empty; // Teacher/Admin who recorded

        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("StudentProfileId")]
        public virtual StudentProfile StudentProfile { get; set; } = null!;

        [ForeignKey("RecordedById")]
        public virtual ApplicationUser RecordedBy { get; set; } = null!;
    }

    /// <summary>
    /// Attendance status options
    /// </summary>
    public enum AttendanceStatus
    {
        Present = 1,
        Absent = 2,
        Late = 3,
        Excused = 4,
        Sick = 5,
        EarlyDismissal = 6
    }
}
