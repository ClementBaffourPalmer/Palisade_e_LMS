using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// Extended student profile with personal information and academic details
    /// </summary>
    public class StudentProfile
    {
        public int Id { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string StudentNumber { get; set; } = string.Empty; // Unique student identifier

        [Required]
        [StringLength(100)]
        public string Class { get; set; } = string.Empty; // e.g., "Primary 6", "JHS 1"

        [StringLength(100)]
        public string Section { get; set; } = string.Empty; // e.g., "A", "B"

        [Required]
        public AcademicLevel AcademicLevel { get; set; }

        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [StringLength(10)]
        public string Gender { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [StringLength(100)]
        public string EmergencyContact { get; set; } = string.Empty;

        [StringLength(20)]
        public string EmergencyPhone { get; set; } = string.Empty;

        [StringLength(200)]
        public string MedicalInfo { get; set; } = string.Empty; // Allergies, conditions, etc.

        [DataType(DataType.Date)]
        public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("StudentId")]
        public virtual ApplicationUser Student { get; set; } = null!;
        
        public virtual ICollection<Attendance> AttendanceRecords { get; set; } = new List<Attendance>();
        public virtual ICollection<ClassPromotion> PromotionHistory { get; set; } = new List<ClassPromotion>();
        public virtual ICollection<ParentStudentRelation> ParentRelations { get; set; } = new List<ParentStudentRelation>();
        public virtual ICollection<AssignmentSubmission> AssignmentSubmissions { get; set; } = new List<AssignmentSubmission>();
    }

    /// <summary>
    /// Academic levels in the school system
    /// </summary>
    public enum AcademicLevel
    {
        Nursery = 1,
        KG1 = 2,
        KG2 = 3,
        Primary1 = 4,
        Primary2 = 5,
        Primary3 = 6,
        Primary4 = 7,
        Primary5 = 8,
        Primary6 = 9,
        JHS1 = 10,
        JHS2 = 11,
        JHS3 = 12
    }
}
