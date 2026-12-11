using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Application.Services;

public class FacultyService : IFacultyService
{
    private static readonly string[] NoIncludes = Array.Empty<string>();

    private readonly IUnitOfWork _unitOfWork;

    public FacultyService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    private static string FullName(AppUser? user, string fallback)
    {
        if (user == null) return fallback;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? fallback : name;
    }

    private async Task<Faculty?> GetFacultyAsync(string userId)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.UserId == userId);
        return faculties.FirstOrDefault();
    }

    // Selected semester; if none is selected, fall back to the active semester, then the latest semester
    private async Task<Semester?> ResolveSemesterAsync(Guid? semesterId)
    {
        var all = (await _unitOfWork.Repository<Semester>().FindAsync(s => true)).ToList();

        if (semesterId.HasValue)
        {
            var chosen = all.FirstOrDefault(s => s.Id == semesterId.Value);
            if (chosen != null) return chosen;
        }

        return all.FirstOrDefault(s => s.IsActive)
               ?? all.OrderByDescending(s => s.StartDate).FirstOrDefault();
    }

    public async Task<IEnumerable<Semester>> GetSemestersAsync()
    {
        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => true);
        return semesters.OrderByDescending(s => s.StartDate).ToList();
    }

    // ===== Assigned Classes =====
    public async Task<TeachingClassesDto> GetTeachingClassesAsync(string userId, Guid? semesterId, string? search)
    {
        var semester = await ResolveSemesterAsync(semesterId);
        var result = new TeachingClassesDto
        {
            SemesterId = semester?.Id,
            SemesterName = semester?.Name
        };

        var faculty = await GetFacultyAsync(userId);
        if (faculty == null) return result;

        var facultyId = faculty.Id;
        var term = search?.Trim();

        Expression<Func<Course, bool>> predicate = c =>
            c.AssignedFacultyId == facultyId &&
            (string.IsNullOrEmpty(term) || c.Code.Contains(term) || c.Title.Contains(term));

        var courses = await _unitOfWork.Repository<Course>().FindAsync(predicate, "Department");
        var enrollments = _unitOfWork.Repository<Enrollment>();
        var semId = semester?.Id ?? Guid.Empty;

        foreach (var c in courses.OrderBy(c => c.Code))
        {
            var courseId = c.Id;
            var studentCount = semester == null
                ? 0
                : await enrollments.CountAsync(e => e.CourseId == courseId && e.SemesterId == semId);
            var ungraded = semester == null
                ? 0
                : await enrollments.CountAsync(e => e.CourseId == courseId && e.SemesterId == semId && e.Grade == null);

            result.Classes.Add(new TeachingClassDto
            {
                CourseId = c.Id,
                Code = c.Code,
                Title = c.Title,
                Credits = c.Credits,
                DepartmentName = c.Department?.Name ?? string.Empty,
                StudentCount = studentCount,
                UngradedCount = ungraded
            });
        }

        return result;
    }

    // ===== Class Student Roster =====
    public async Task<ClassDetailDto?> GetClassDetailAsync(string userId, Guid courseId, ClassFilter filter)
    {
        var faculty = await GetFacultyAsync(userId);
        if (faculty == null) return null;

        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(courseId, "Department");

        // Authorization check: the course must be assigned to this faculty member
        if (course == null || course.AssignedFacultyId != faculty.Id) return null;

        var semester = await ResolveSemesterAsync(filter.SemesterId);
        var semId = semester?.Id ?? Guid.Empty;

        var enrollments = semester == null
            ? new List<Enrollment>()
            : (await _unitOfWork.Repository<Enrollment>()
                .FindAsync(e => e.CourseId == courseId && e.SemesterId == semId, "Student.User")).ToList();

        var students = enrollments
            .Select(e => new ClassStudentDto
            {
                EnrollmentId = e.Id,
                StudentCode = e.Student?.StudentId ?? string.Empty,
                StudentName = FullName(e.Student?.User, e.Student?.StudentId ?? "N/A"),
                Email = e.Student?.User?.Email ?? string.Empty,
                Grade = e.Grade
            })
            .OrderBy(s => s.StudentCode)
            .ToList();

        var total = students.Count;
        var ungraded = students.Count(s => s.Grade == null);

        IEnumerable<ClassStudentDto> filtered = students;

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            filtered = filtered.Where(s =>
                s.StudentCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.StudentName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Email.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (filter.Status == "ungraded")
            filtered = filtered.Where(s => s.Grade == null);
        else if (filter.Status == "graded")
            filtered = filtered.Where(s => s.Grade != null);

        return new ClassDetailDto
        {
            CourseId = course.Id,
            Code = course.Code,
            Title = course.Title,
            Credits = course.Credits,
            DepartmentName = course.Department?.Name ?? string.Empty,
            SemesterId = semester?.Id,
            SemesterName = semester?.Name,
            TotalStudents = total,
            UngradedCount = ungraded,
            Students = filtered.ToList()
        };
    }

    // ===== Save Grades =====
    public async Task<(bool Success, string? Error)> SaveGradesAsync(
        string userId, Guid courseId, Guid semesterId, IEnumerable<GradeInputDto> grades)
    {
        var faculty = await GetFacultyAsync(userId);
        if (faculty == null) return (false, "Faculty profile not found.");

        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(courseId, NoIncludes);
        if (course == null || course.AssignedFacultyId != faculty.Id)
            return (false, "You do not have permission to enter grades for this course.");

        var inputs = grades.ToList();
        if (inputs.Any(g => g.Grade is < 0 or > 10))
            return (false, "Grades must be between 0 and 10.");

        // Only accept enrollment records belonging to this specific class (course and semester)
        var enrollments = (await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.CourseId == courseId && e.SemesterId == semesterId))
            .ToDictionary(e => e.Id);

        if (inputs.Any(g => !enrollments.ContainsKey(g.EnrollmentId)))
            return (false, "Invalid data: one or more students do not belong to this class.");

        foreach (var input in inputs)
        {
            var enrollment = enrollments[input.EnrollmentId];
            enrollment.Grade = input.Grade.HasValue ? Math.Round(input.Grade.Value, 1) : null;
            enrollment.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Enrollment>().Update(enrollment);
        }

        await _unitOfWork.CompleteAsync();
        return (true, null);
    }
}