using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    public class VirtualClassroom
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string TeacherId { get; set; } = string.Empty;

        public DateTime ScheduledDate { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        [StringLength(500)]
        public string MeetingLink { get; set; } = string.Empty;

        [StringLength(100)]
        public string MeetingId { get; set; } = string.Empty;

        [StringLength(100)]
        public string Passcode { get; set; } = string.Empty;

        [StringLength(20)]
        public string Status { get; set; } = "Scheduled"; // Scheduled, Active, Completed, Cancelled

        [StringLength(20)]
        public string Platform { get; set; } = "Zoom"; // Zoom, Teams, Meet, Jitsi

        public bool IsRecorded { get; set; } = false;

        [StringLength(500)]
        public string RecordingLink { get; set; } = string.Empty;

        public int MaxParticipants { get; set; } = 50;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        [ForeignKey("TeacherId")]
        public virtual ApplicationUser Teacher { get; set; } = null!;

        public virtual ICollection<VirtualClassroomParticipant> Participants { get; set; } = new List<VirtualClassroomParticipant>();
    }

    public class VirtualClassroomParticipant
    {
        public int Id { get; set; }

        public int VirtualClassroomId { get; set; }

        [StringLength(50)]
        public string StudentId { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; }

        public DateTime? LeftAt { get; set; }

        public bool IsPresent { get; set; } = false;

        [StringLength(500)]
        public string Notes { get; set; } = string.Empty;

        // Navigation properties
        [ForeignKey("VirtualClassroomId")]
        public virtual VirtualClassroom VirtualClassroom { get; set; } = null!;

        [ForeignKey("StudentId")]
        public virtual ApplicationUser Student { get; set; } = null!;
    }
}
