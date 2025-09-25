using System.ComponentModel.DataAnnotations;

namespace Palisade_e_LMS.Models
{
    public class SupportTicket
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string IssueType { get; set; } = string.Empty;

        [StringLength(20)]
        public string Status { get; set; } = "Open";

        [StringLength(20)]
        public string Priority { get; set; } = "Medium";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ResolvedAt { get; set; }

        [StringLength(50)]
        public string? AssignedToId { get; set; }

        [StringLength(2000)]
        public string? AdminResponse { get; set; }

        // Navigation properties
        public virtual ApplicationUser? AssignedTo { get; set; }
    }
}
