using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Content> Contents { get; set; }
        public DbSet<SystemSettings> SystemSettings { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<VirtualClassroom> VirtualClassrooms { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Answer> Answers { get; set; }
        public DbSet<QuizResult> QuizResults { get; set; }

        // Student Management
        public DbSet<StudentProfile> StudentProfiles { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<ClassPromotion> ClassPromotions { get; set; }

        // Parent/Guardian Access
        public DbSet<ParentGuardian> ParentGuardians { get; set; }
        public DbSet<ParentStudentRelation> ParentStudentRelations { get; set; }
        public DbSet<ParentNotification> ParentNotifications { get; set; }

        // Timetable & Calendar
        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<ExamSchedule> ExamSchedules { get; set; }
        public DbSet<CalendarEvent> CalendarEvents { get; set; }

        // Assignments & Submissions
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<AssignmentSubmission> AssignmentSubmissions { get; set; }

        // Communication Tools
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<AnnouncementView> AnnouncementViews { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Forum> Forums { get; set; }
        public DbSet<ForumPost> ForumPosts { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure relationships
            builder.Entity<Content>()
                .HasOne(c => c.UploadedBy)
                .WithMany(u => u.UploadedContent)
                .HasForeignKey(c => c.UploadedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Quiz>()
                .HasOne(q => q.CreatedBy)
                .WithMany(u => u.CreatedQuizzes)
                .HasForeignKey(q => q.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Question>()
                .HasOne(q => q.Quiz)
                .WithMany(quiz => quiz.Questions)
                .HasForeignKey(q => q.QuizId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Answer>()
                .HasOne(a => a.Question)
                .WithMany(q => q.Answers)
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<QuizResult>()
                .HasOne(qr => qr.Student)
                .WithMany(u => u.QuizResults)
                .HasForeignKey(qr => qr.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<QuizResult>()
                .HasOne(qr => qr.Quiz)
                .WithMany(q => q.Results)
                .HasForeignKey(qr => qr.QuizId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Answer>()
                .HasOne(a => a.Question)
                .WithMany(q => q.Answers)
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Student Management Relationships
            builder.Entity<StudentProfile>()
                .HasOne(sp => sp.Student)
                .WithOne()
                .HasForeignKey<StudentProfile>(sp => sp.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StudentProfile>()
                .HasIndex(sp => sp.StudentNumber)
                .IsUnique();

            builder.Entity<Attendance>()
                .HasOne(a => a.StudentProfile)
                .WithMany(sp => sp.AttendanceRecords)
                .HasForeignKey(a => a.StudentProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Attendance>()
                .HasOne(a => a.RecordedBy)
                .WithMany()
                .HasForeignKey(a => a.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClassPromotion>()
                .HasOne(cp => cp.StudentProfile)
                .WithMany(sp => sp.PromotionHistory)
                .HasForeignKey(cp => cp.StudentProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ClassPromotion>()
                .HasOne(cp => cp.ApprovedBy)
                .WithMany()
                .HasForeignKey(cp => cp.ApprovedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Parent/Guardian Relationships
            builder.Entity<ParentGuardian>()
                .HasOne(pg => pg.User)
                .WithOne()
                .HasForeignKey<ParentGuardian>(pg => pg.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ParentStudentRelation>()
                .HasOne(psr => psr.Parent)
                .WithMany(pg => pg.StudentRelations)
                .HasForeignKey(psr => psr.ParentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ParentStudentRelation>()
                .HasOne(psr => psr.StudentProfile)
                .WithMany(sp => sp.ParentRelations)
                .HasForeignKey(psr => psr.StudentProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ParentNotification>()
                .HasOne(pn => pn.Parent)
                .WithMany(pg => pg.Notifications)
                .HasForeignKey(pn => pn.ParentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ParentNotification>()
                .HasOne(pn => pn.StudentProfile)
                .WithMany()
                .HasForeignKey(pn => pn.StudentProfileId)
                .OnDelete(DeleteBehavior.SetNull);

            // Schedule Relationships
            builder.Entity<Schedule>()
                .HasOne(s => s.Teacher)
                .WithMany()
                .HasForeignKey(s => s.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ExamSchedule>()
                .HasOne(es => es.Teacher)
                .WithMany()
                .HasForeignKey(es => es.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CalendarEvent>()
                .HasOne(ce => ce.CreatedBy)
                .WithMany()
                .HasForeignKey(ce => ce.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Assignment Relationships
            builder.Entity<Assignment>()
                .HasOne(a => a.Teacher)
                .WithMany()
                .HasForeignKey(a => a.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AssignmentSubmission>()
                .HasOne(asub => asub.Assignment)
                .WithMany(a => a.Submissions)
                .HasForeignKey(asub => asub.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AssignmentSubmission>()
                .HasOne(asub => asub.StudentProfile)
                .WithMany(sp => sp.AssignmentSubmissions)
                .HasForeignKey(asub => asub.StudentProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AssignmentSubmission>()
                .HasOne(asub => asub.GradedBy)
                .WithMany()
                .HasForeignKey(asub => asub.GradedById)
                .OnDelete(DeleteBehavior.SetNull);

            // Communication Relationships
            builder.Entity<Announcement>()
                .HasOne(ann => ann.CreatedBy)
                .WithMany()
                .HasForeignKey(ann => ann.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AnnouncementView>()
                .HasOne(av => av.Announcement)
                .WithMany(ann => ann.Views)
                .HasForeignKey(av => av.AnnouncementId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AnnouncementView>()
                .HasOne(av => av.User)
                .WithMany()
                .HasForeignKey(av => av.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany(pg => pg.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany(pg => pg.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.ParentMessage)
                .WithMany(pm => pm.Replies)
                .HasForeignKey(m => m.ParentMessageId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Forum>()
                .HasOne(f => f.CreatedBy)
                .WithMany()
                .HasForeignKey(f => f.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ForumPost>()
                .HasOne(fp => fp.Forum)
                .WithMany(f => f.Posts)
                .HasForeignKey(fp => fp.ForumId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ForumPost>()
                .HasOne(fp => fp.Author)
                .WithMany()
                .HasForeignKey(fp => fp.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ForumPost>()
                .HasOne(fp => fp.ParentPost)
                .WithMany(pp => pp.Replies)
                .HasForeignKey(fp => fp.ParentPostId)
                .OnDelete(DeleteBehavior.SetNull);

        }
    }
}
