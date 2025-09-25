using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Palisade_e_LMS.Models
{
    public class QuizResult
    {
        public int Id { get; set; }

        public int Score { get; set; }

        public int TotalPoints { get; set; }

        public double Percentage => TotalPoints > 0 ? (double)Score / TotalPoints * 100 : 0;

        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

        public int AttemptNumber { get; set; } = 1;

        public TimeSpan TimeTaken { get; set; }

        // Foreign keys
        [Required]
        public string StudentId { get; set; } = string.Empty;

        public int QuizId { get; set; }

        // Navigation properties
        [ForeignKey("StudentId")]
        public virtual ApplicationUser Student { get; set; } = null!;

        [ForeignKey("QuizId")]
        public virtual Quiz Quiz { get; set; } = null!;

        public virtual ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
    }

    public class StudentAnswer
    {
        public int Id { get; set; }

        [Required]
        public string AnswerText { get; set; } = string.Empty;

        public bool IsCorrect { get; set; }

        public int PointsEarned { get; set; }

        // Foreign keys
        public int QuizResultId { get; set; }
        public int QuestionId { get; set; }
        public int? SelectedAnswerId { get; set; } // For multiple choice questions

        // Navigation properties
        [ForeignKey("QuizResultId")]
        public virtual QuizResult QuizResult { get; set; } = null!;

        [ForeignKey("QuestionId")]
        public virtual Question Question { get; set; } = null!;

        [ForeignKey("SelectedAnswerId")]
        public virtual Answer? SelectedAnswer { get; set; }
    }
}
