using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Palisade_e_LMS.Models;

namespace Palisade_e_LMS.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Database is already created in Program.cs

            // Create roles
            string[] roles = { "Admin", "Teacher", "Student" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Create default admin user
            if (await userManager.FindByEmailAsync("admin@palisade.com") == null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = "admin@palisade.com",
                    Email = "admin@palisade.com",
                    FirstName = "System",
                    LastName = "Administrator",
                    Role = UserRole.Admin,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Create sample teacher
            if (await userManager.FindByEmailAsync("teacher@palisade.com") == null)
            {
                var teacherUser = new ApplicationUser
                {
                    UserName = "teacher@palisade.com",
                    Email = "teacher@palisade.com",
                    FirstName = "John",
                    LastName = "Teacher",
                    Role = UserRole.Teacher,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(teacherUser, "Teacher123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(teacherUser, "Teacher");
                }
            }

            // Create sample students with profiles
            var sampleStudents = new[]
            {
                new { Email = "student1@palisade.com", FirstName = "Jane", LastName = "Smith", Class = "Primary 1", StudentNumber = "P1001" },
                new { Email = "student2@palisade.com", FirstName = "John", LastName = "Doe", Class = "Primary 1", StudentNumber = "P1002" },
                new { Email = "student3@palisade.com", FirstName = "Alice", LastName = "Johnson", Class = "Primary 2", StudentNumber = "P2001" },
                new { Email = "student4@palisade.com", FirstName = "Bob", LastName = "Wilson", Class = "Primary 2", StudentNumber = "P2002" },
                new { Email = "student5@palisade.com", FirstName = "Emma", LastName = "Brown", Class = "JHS 1", StudentNumber = "J1001" },
                new { Email = "student6@palisade.com", FirstName = "Michael", LastName = "Davis", Class = "JHS 1", StudentNumber = "J1002" }
            };

            foreach (var studentData in sampleStudents)
            {
                if (await userManager.FindByEmailAsync(studentData.Email) == null)
                {
                    var studentUser = new ApplicationUser
                    {
                        UserName = studentData.Email,
                        Email = studentData.Email,
                        FirstName = studentData.FirstName,
                        LastName = studentData.LastName,
                        Role = UserRole.Student,
                        EmailConfirmed = true
                    };

                    var result = await userManager.CreateAsync(studentUser, "Student123!");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(studentUser, "Student");

                        // Create student profile
                        var studentProfile = new StudentProfile
                        {
                            StudentId = studentUser.Id,
                            Student = studentUser,
                            StudentNumber = studentData.StudentNumber,
                            Class = studentData.Class,
                            AcademicLevel = GetAcademicLevel(studentData.Class),
                            EnrollmentDate = DateTime.UtcNow.AddMonths(-6), // Enrolled 6 months ago
                            IsActive = true
                        };

                        context.StudentProfiles.Add(studentProfile);
                    }
                }
            }

            // Create sample schedules for the classes
            await SeedScheduleData(context);

            await context.SaveChangesAsync();
        }

        private static async Task SeedScheduleData(ApplicationDbContext context)
        {
            // Check if schedules already exist
            if (context.Schedules.Any())
                return;

            var teacher = context.Users.FirstOrDefault(u => u.Email == "teacher@palisade.com");
            if (teacher == null) return;

            var schedules = new List<Schedule>
            {
                // Primary 1 Schedule
                new Schedule { ClassName = "Primary 1", Subject = "Mathematics", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(8, 45, 0), Room = "Room 101", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 1", Subject = "English", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(8, 45, 0), EndTime = new TimeSpan(9, 30, 0), Room = "Room 101", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 1", Subject = "Science", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 45, 0), EndTime = new TimeSpan(10, 30, 0), Room = "Room 101", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 1", Subject = "Social Studies", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(10, 30, 0), EndTime = new TimeSpan(11, 15, 0), Room = "Room 101", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },

                new Schedule { ClassName = "Primary 1", Subject = "English", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(8, 45, 0), Room = "Room 101", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 1", Subject = "Mathematics", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(8, 45, 0), EndTime = new TimeSpan(9, 30, 0), Room = "Room 101", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 1", Subject = "Art", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(9, 45, 0), EndTime = new TimeSpan(10, 30, 0), Room = "Art Room", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },

                // Primary 2 Schedule
                new Schedule { ClassName = "Primary 2", Subject = "Mathematics", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(8, 45, 0), Room = "Room 102", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 2", Subject = "English", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(8, 45, 0), EndTime = new TimeSpan(9, 30, 0), Room = "Room 102", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "Primary 2", Subject = "Science", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 45, 0), EndTime = new TimeSpan(10, 30, 0), Room = "Room 102", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },

                // JHS 1 Schedule
                new Schedule { ClassName = "JHS 1", Subject = "Mathematics", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(8, 45, 0), Room = "Room 201", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "JHS 1", Subject = "English", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(8, 45, 0), EndTime = new TimeSpan(9, 30, 0), Room = "Room 201", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "JHS 1", Subject = "Physics", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 45, 0), EndTime = new TimeSpan(10, 30, 0), Room = "Lab 1", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true },
                new Schedule { ClassName = "JHS 1", Subject = "Chemistry", TeacherId = teacher.Id, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(10, 30, 0), EndTime = new TimeSpan(11, 15, 0), Room = "Lab 2", AcademicTerm = "Term 1", AcademicYear = "2024/2025", IsActive = true }
            };

            context.Schedules.AddRange(schedules);
        }

        private static AcademicLevel GetAcademicLevel(string className)
        {
            return className switch
            {
                "Nursery 1" => AcademicLevel.Nursery,
                "KG 1" => AcademicLevel.KG1,
                "KG 2" => AcademicLevel.KG2,
                "Primary 1" => AcademicLevel.Primary1,
                "Primary 2" => AcademicLevel.Primary2,
                "Primary 3" => AcademicLevel.Primary3,
                "Primary 4" => AcademicLevel.Primary4,
                "Primary 5" => AcademicLevel.Primary5,
                "Primary 6" => AcademicLevel.Primary6,
                "JHS 1" => AcademicLevel.JHS1,
                "JHS 2" => AcademicLevel.JHS2,
                "JHS 3" => AcademicLevel.JHS3,
                _ => AcademicLevel.Primary1
            };
        }
    }
}
