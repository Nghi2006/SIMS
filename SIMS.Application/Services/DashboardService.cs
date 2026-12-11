using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public DashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    private static string FullName(AppUser? user, string fallback)
    {
        if (user == null) return fallback;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? fallback : name;
    }

    private async Task<List<Semester>> GetActiveSemestersAsync()
    {
        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
        return semesters.ToList();
    }

    // ===================== ADMINISTRATOR =====================
    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var students = _unitOfWork.Repository<Student>();
        var faculties = _unitOfWork.Repository<Faculty>();
        var courses = _unitOfWork.Repository<Course>();
        var departmentRepo = _unitOfWork.Repository<Department>();

        var departments = (await departmentRepo.FindAsync(d => true)).OrderBy(d => d.Code).ToList();

        // Department statistics (few departments, so counting per department is fast enough)
        var stats = new List<DashboardDepartmentStatDto>();
        foreach (var d in departments)
        {
            var id = d.Id;
            stats.Add(new DashboardDepartmentStatDto
            {
                Code = d.Code,
                Name = d.Name,
                StudentCount = await students.CountAsync(s => s.DepartmentId == id),
                FacultyCount = await faculties.CountAsync(f => f.DepartmentId == id),
                CourseCount = await courses.CountAsync(c => c.DepartmentId == id)
            });
        }

        // Latest 8 course enrollments
        var recent = await _unitOfWork.Repository<Enrollment>().GetPagedAsync(
            null,
            q => q.OrderByDescending(e => e.EnrollmentDate),
            1, 8,
            "Student.User", "Course", "Semester");

        var activeSemester = (await GetActiveSemestersAsync()).FirstOrDefault();

        return new AdminDashboardDto
        {
            TotalStudents = await students.CountAsync(),
            TotalFaculties = await faculties.CountAsync(),
            TotalDepartments = departments.Count,
            TotalCourses = await courses.CountAsync(),
            UnassignedCourses = await courses.CountAsync(c => c.AssignedFacultyId == null),
            ActiveSemesterName = activeSemester?.Name,
            DepartmentStats = stats,
            RecentEnrollments = recent.Items.Select(e => new DashboardRecentEnrollmentDto
            {
                StudentName = FullName(e.Student?.User, e.Student?.StudentId ?? "N/A"),
                StudentCode = e.Student?.StudentId ?? string.Empty,
                CourseCode = e.Course?.Code ?? string.Empty,
                CourseTitle = e.Course?.Title ?? string.Empty,
                SemesterName = e.Semester?.Name ?? string.Empty,
                EnrollmentDate = e.EnrollmentDate,
                Grade = e.Grade
            }).ToList()
        };
    }

    // ===================== FACULTY =====================
    public async Task<FacultyDashboardDto?> GetFacultyDashboardAsync(string userId)
    {
        var faculty = (await _unitOfWork.Repository<Faculty>()
            .FindAsync(f => f.UserId == userId, "User", "Department")).FirstOrDefault();
        if (faculty == null) return null;

        var activeSemesters = await GetActiveSemestersAsync();
        var activeIds = activeSemesters.Select(s => s.Id).ToList();

        var facultyId = faculty.Id;
        var courses = await _unitOfWork.Repository<Course>()
            .FindAsync(c => c.AssignedFacultyId == facultyId);

        var enrollments = _unitOfWork.Repository<Enrollment>();
        var classes = new List<DashboardTeachingClassDto>();

        foreach (var c in courses.OrderBy(c => c.Code))
        {
            var courseId = c.Id;
            classes.Add(new DashboardTeachingClassDto
            {
                CourseId = c.Id,
                Code = c.Code,
                Title = c.Title,
                Credits = c.Credits,
                // Only count students in active semesters
                StudentCount = await enrollments.CountAsync(e =>
                    e.CourseId == courseId && activeIds.Contains(e.SemesterId)),
                UngradedCount = await enrollments.CountAsync(e =>
                    e.CourseId == courseId && activeIds.Contains(e.SemesterId) && e.Grade == null)
            });
        }

        return new FacultyDashboardDto
        {
            FullName = FullName(faculty.User, faculty.FacultyId),
            Title = faculty.Title,
            DepartmentName = faculty.Department?.Name ?? string.Empty,
            ActiveSemesterName = activeSemesters.FirstOrDefault()?.Name,
            CourseCount = classes.Count,
            TotalStudents = classes.Sum(x => x.StudentCount),
            TotalUngraded = classes.Sum(x => x.UngradedCount),
            Classes = classes
        };
    }

    // ===================== STUDENT =====================
    public async Task<StudentDashboardDto?> GetStudentDashboardAsync(string userId)
    {
        var student = (await _unitOfWork.Repository<Student>()
            .FindAsync(s => s.UserId == userId, "User", "Department")).FirstOrDefault();
        if (student == null) return null;

        var activeSemesters = await GetActiveSemestersAsync();
        var activeIds = activeSemesters.Select(s => s.Id).ToList();

        var studentId = student.Id;
        var enrollments = (await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == studentId, "Course.AssignedFaculty.User", "Semester")).ToList();

        var current = enrollments.Where(e => activeIds.Contains(e.SemesterId)).ToList();

        // Latest academic record (GPA, CPA, academic status)
        var recordPage = await _unitOfWork.Repository<AcademicRecord>().GetPagedAsync(
            r => r.StudentId == studentId,
            q => q.OrderByDescending(r => r.Semester!.StartDate),
            1, 1,
            "Semester");
        var record = recordPage.Items.FirstOrDefault();

        return new StudentDashboardDto
        {
            FullName = FullName(student.User, student.StudentId),
            StudentCode = student.StudentId,
            DepartmentName = student.Department?.Name ?? string.Empty,
            AvatarPath = student.User?.AvatarPath,
            ActiveSemesterName = activeSemesters.FirstOrDefault()?.Name,
            CurrentCourseCount = current.Count,
            CurrentCredits = current.Sum(e => e.Course?.Credits ?? 0),
            CompletedCourseCount = enrollments.Count(e => e.Grade != null),
            Gpa = record?.GPA,
            Cpa = record?.CPA,
            AcademicStatus = record?.AcademicStatus,
            CurrentCourses = current
                .OrderBy(e => e.Course?.Code)
                .Select(e => new DashboardCourseItemDto
                {
                    CourseCode = e.Course?.Code ?? string.Empty,
                    CourseTitle = e.Course?.Title ?? string.Empty,
                    Credits = e.Course?.Credits ?? 0,
                    LecturerName = e.Course?.AssignedFaculty?.User == null
                        ? string.Empty
                        : FullName(e.Course.AssignedFaculty.User, string.Empty),
                    SemesterName = e.Semester?.Name ?? string.Empty,
                    Grade = e.Grade
                }).ToList()
        };
    }
}