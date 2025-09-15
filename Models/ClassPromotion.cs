using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    /// <summary>
    /// Tracks student class promotions and academic progression
    /// </summary>
    public class ClassPromotion
    {
        public int Id { get; set; }

        [Required]
        public int StudentProfileId { get; set; }

        [Required]
        [StringLength(100)]
        public string FromClass { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ToClass { get; set; } = string.Empty;

        [Required]
        public AcademicLevel FromLevel { get; set; }

        [Required]
        public AcademicLevel ToLevel { get; set; }

        [Required]
        [StringLength(20)]
        public string AcademicYear { get; set; } = string.Empty; // e.g., "2023/2024"

        [Required]
        public PromotionStatus Status { get; set; }

        public double? FinalGrade { get; set; }

        [StringLength(500)]
        public string Comments { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime PromotionDate { get; set; }

        [Required]
        public string ApprovedById { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("StudentProfileId")]
        public virtual StudentProfile StudentProfile { get; set; } = null!;

        [ForeignKey("ApprovedById")]
        public virtual ApplicationUser ApprovedBy { get; set; } = null!;
    }

    /// <summary>
    /// Promotion status options
    /// </summary>
    public enum PromotionStatus
    {
        Promoted = 1,
        Repeated = 2,
        Conditional = 3,
        Transferred = 4,
        Graduated = 5
    }
}
