# Palisade e-LMS (Learning Management System)

A comprehensive, cross-platform Learning Management System built with ASP.NET Core 8.0, featuring role-based access control for Administrators, Teachers, and Students.

## Features

### 🔐 Role-Based Access Control
- **Admin**: Full system management, user oversight, content and quiz management
- **Teacher**: Content upload, quiz creation and management, student result tracking
- **Student**: Content access, quiz participation, result viewing

### 📚 Content Management
- Upload and manage educational content (PDF, DOC, PPT, videos, images)
- File size validation and type checking
- Secure file storage and download

### 📝 Interactive Quiz System
- Multiple question types (Multiple Choice, True/False, Short Answer)
- Timed quizzes with automatic submission
- Real-time progress tracking
- Automatic grading and detailed results
- Quiz retake functionality

### 📊 Analytics & Reporting
- Student performance tracking
- Quiz statistics and analytics
- Grade calculation and progress monitoring

## Technology Stack

- **Backend**: ASP.NET Core 8.0
- **Database**: SQLite (cross-platform)
- **Authentication**: ASP.NET Core Identity
- **Frontend**: HTML5, CSS3, Bootstrap 5, JavaScript
- **Icons**: Font Awesome 6

## Prerequisites

- .NET 8.0 SDK or later
- Any modern web browser
- Operating System: Windows, macOS, or Linux

## Installation & Setup

### 1. Clone or Download the Project
```bash
# If using Git
git clone <repository-url>
cd Palisade_e_LMS

# Or download and extract the ZIP file
```

### 2. Restore Dependencies
```bash
dotnet restore
```

### 3. Build the Project
```bash
dotnet build
```

### 4. Run the Application
```bash
dotnet run
```

The application will start and be available at:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001`

## Default User Accounts

The system comes with pre-configured demo accounts:

| Role | Email | Password |
|------|-------|----------|
| Administrator | admin@palisade.com | Admin123! |
| Teacher | teacher@palisade.com | Teacher123! |
| Student | student@palisade.com | Student123! |

## Project Structure

```
Palisade_e_LMS/
├── Controllers/           # MVC Controllers
│   ├── AdminController.cs
│   ├── HomeController.cs
│   ├── StudentController.cs
│   └── TeacherController.cs
├── Data/                  # Database Context & Seeding
│   ├── ApplicationDbContext.cs
│   └── DbSeeder.cs
├── Models/                # Data Models
│   ├── Content.cs
│   ├── Quiz.cs
│   ├── QuizResult.cs
│   └── User.cs
├── Views/                 # Razor Views
│   ├── Admin/
│   ├── Home/
│   ├── Shared/
│   ├── Student/
│   └── Teacher/
├── wwwroot/              # Static Files
│   ├── css/
│   ├── js/
│   └── uploads/          # Uploaded content storage
├── Program.cs            # Application entry point
├── appsettings.json      # Configuration
└── Palisade_e_LMS.csproj # Project file
```

## 🎯 Key Features Implemented

### Authentication & Authorization
- Role-based access control (Admin, Teacher, Student)
- Secure login/logout functionality
- Password visibility toggle
- User session management

### Student Management
- Comprehensive student profiles with academic information
- Student profile editing with validation
- Class assignment and academic level tracking
- Emergency contact management

### Schedule Management
- Interactive weekly timetable display
- Class-specific schedule viewing
- Teacher and room assignment
- Academic term and year tracking

### Attendance System
- Daily attendance marking for teachers
- Student attendance reports with statistics
- Date range filtering for attendance records
- Attendance status tracking (Present, Absent, Late, Excused)

### Academic Features
- Assignment creation and submission system
- Quiz management and taking functionality
- Grade tracking and reporting
- Academic performance analytics

## 📊 Database Models

### Core Entities
- **ApplicationUser**: System users (Admin, Teacher, Student)
- **StudentProfile**: Detailed student information
- **Schedule**: Class timetables and scheduling
- **Attendance**: Daily attendance records
- **Assignment**: Assignment management
- **Quiz**: Quiz and assessment system

## Security Features

- Password requirements (uppercase, lowercase, digits, minimum length)
- Role-based authorization
- Secure file upload with type and size validation
- SQL injection protection via Entity Framework
- CSRF protection
- Secure session management

## Customization

### Adding New User Roles
1. Update the `UserRole` enum in `Models/User.cs`
2. Add role-specific controllers and views
3. Update navigation in `Views/Shared/_Layout.cshtml`
4. Add authorization attributes to controllers

### Modifying Quiz Types
1. Update `QuestionType` enum in `Models/Quiz.cs`
2. Modify quiz creation forms in Teacher views
3. Update quiz taking logic in Student controller and views

### Styling Customization
- Modify `wwwroot/css/site.css` for custom styling
- Update Bootstrap theme by changing CDN links in `_Layout.cshtml`
- Customize colors and branding in CSS variables

## Deployment

### Local Development
```bash
dotnet run --environment Development
```

### Production Deployment
1. **Publish the application**:
   ```bash
   dotnet publish -c Release -o ./publish
   ```

2. **Deploy to web server** (IIS, Apache, Nginx)
3. **Configure HTTPS** in production environment
4. **Set production connection string** in `appsettings.Production.json`

### Docker Deployment (Optional)
Create a `Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Palisade_e_LMS.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Palisade_e_LMS.dll"]
```

## Troubleshooting

### Common Issues

1. **Database Connection Error**
   - Ensure SQLite is supported on your platform
   - Check file permissions for database creation

2. **File Upload Issues**
   - Verify `wwwroot/uploads` directory exists and is writable
   - Check file size limits in web server configuration

3. **Authentication Problems**
   - Clear browser cookies and cache
   - Verify user roles are properly assigned

4. **Performance Issues**
   - Enable response compression in production
   - Implement database indexing for large datasets
   - Consider file storage optimization for large uploads

### Logs and Debugging
- Check console output for detailed error messages
- Enable detailed logging in `appsettings.json`
- Use browser developer tools for client-side issues

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Test thoroughly
5. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Support

For support and questions:
- Create an issue in the repository
- Check the troubleshooting section above
- Review the code documentation

## Version History

- **v1.0.0** - Initial release with core LMS functionality
  - User management with role-based access
  - Content upload and management
  - Interactive quiz system
  - Result tracking and analytics

---

**Built with ❤️ using ASP.NET Core 8.0**
