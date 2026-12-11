using Microsoft.AspNetCore.Identity;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Application.Services;

public class StudentPortalService : IStudentPortalService
{
    private const double PassMark = 5.0;
    private static readonly string[] NoIncludes = Array.Empty<string>();

    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;

    public StudentPortalService(IUnitOfWork unitOfWork, UserManager<AppUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    private static string FullName(AppUser? user, string fallback)
    {
        if (user == null) return fallback;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? fallback : name;
    }

    private async Task<Student?> GetStudentAsync(string userId, params string[] includes)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId, includes);
        return students.FirstOrDefault();
    }

    private async Task<Semester?> GetActiveSemesterAsync()
    {
        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => s.IsActive);
        return semesters.FirstOrDefault();
    }

    // ===================== PROFILE =====================
    public async Task<StudentProfileDto?> GetProfileAsync(string userId)
    {
        var student = await GetStudentAsync(userId, "User", "Department");
        if (student == null) return null;

        return new StudentProfileDto
        {
            StudentCode = student.StudentId,
            FullName = FullName(student.User, student.StudentId),
            Email = student.User?.Email ?? string.Empty,
            PhoneNumber = student.User?.PhoneNumber,
            DepartmentName = student.Department?.Name ?? string.Empty,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            EnrollmentDate = student.EnrollmentDate,
            AvatarPath = student.User?.AvatarPath
        };
    }

    public async Task<(bool Success, string? PreviousPath)> UpdateAvatarAsync(string userId, string? avatarPath)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return (false, null);

        var previous = user.AvatarPath;
        user.AvatarPath = avatarPath;

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded ? (true, previous) : (false, null);
    }

    // ===================== COURSE REGISTRATION =====================
    public async Task<RegistrationPageDto?> GetRegistrationAsync(string userId, RegistrationFilter filter)
    {
        var student = await GetStudentAsync(userId, "Department");
        if (student == null) return null;

        var semester = await GetActiveSemesterAsync();
        var studentId = student.Id;

        // Courses the student has already registered for in the current semester
        var enrollments = new List<Enrollment>();
        if (semester != null)
        {
            var semesterId = semester.Id;
            enrollments = (await _unitOfWork.Repository<Enrollment>()
                .FindAsync(e => e.StudentId == studentId && e.SemesterId == semesterId)).ToList();
        }

        var enrolledIds = enrollments.Select(e => e.CourseId).ToList();
        var gradedIds = enrollments.Where(e => e.Grade != null).Select(e => e.CourseId).ToHashSet();

        var registeredCredits = 0;
        if (enrolledIds.Count > 0)
        {
            var enrolledCourses = await _unitOfWork.Repository<Course>().FindAsync(c => enrolledIds.Contains(c.Id));
            registeredCredits = enrolledCourses.Sum(c => c.Credits);
        }

        // Only display courses belonging to the student's department
        var departmentId = student.DepartmentId;
        var term = filter.Search?.Trim();
        var status = filter.Status;

        Expression<Func<Course, bool>> predicate = c =>
            c.DepartmentId == departmentId &&
            (string.IsNullOrEmpty(term) || c.Code.Contains(term) || c.Title.Contains(term)) &&
            (status != "enrolled" || enrolledIds.Contains(c.Id)) &&
            (status != "available" || !enrolledIds.Contains(c.Id));

        var page = await _unitOfWork.Repository<Course>().GetPagedAsync(
            predicate,
            q => q.OrderBy(c => c.Code),
            filter.Page,
            filter.PageSize,
            "AssignedFaculty.User", "PrerequisiteCourse");

        return new RegistrationPageDto
        {
            DepartmentName = student.Department?.Name ?? string.Empty,
            SemesterName = semester?.Name,
            CanRegister = semester != null,
            RegisteredCourseCount = enrolledIds.Count,
            RegisteredCredits = registeredCredits,
            Filter = filter,
            Courses = new PagedResult<RegistrationCourseDto>
            {
                Items = page.Items.Select(c => new RegistrationCourseDto
                {
                    CourseId = c.Id,
                    Code = c.Code,
                    Title = c.Title,
                    Credits = c.Credits,
                    LecturerName = FullName(c.AssignedFaculty?.User, string.Empty),
                    PrerequisiteCode = c.PrerequisiteCourse?.Code,
                    IsEnrolled = enrolledIds.Contains(c.Id),
                    HasGrade = gradedIds.Contains(c.Id)
                }).ToList(),
                TotalCount = page.TotalCount,
                Page = page.Page,
                PageSize = page.PageSize
            }
        };
    }

    public async Task<(bool Success, string? Error)> EnrollAsync(string userId, Guid courseId)
    {
        var student = await GetStudentAsync(userId);
        if (student == null) return (false, "Student profile not found.");

        var semester = await GetActiveSemesterAsync();
        if (semester == null) return (false, "No semester is currently open for registration.");

        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(courseId, NoIncludes);
        if (course == null) return (false, "Course does not exist.");

        // Students may only register for courses within their own department
        if (course.DepartmentId != student.DepartmentId)
            return (false, "You can only register for courses within your own department.");

        var studentId = student.Id;
        var semesterId = semester.Id;

        var alreadyEnrolled = await _unitOfWork.Repository<Enrollment>().CountAsync(e =>
            e.StudentId == studentId && e.CourseId == courseId && e.SemesterId == semesterId);
        if (alreadyEnrolled > 0) return (false, "You are already registered for this course in the current semester.");

        // Prerequisite course: must have a passing grade
        if (course.PrerequisiteCourseId.HasValue)
        {
            var prerequisiteId = course.PrerequisiteCourseId.Value;
            var passed = await _unitOfWork.Repository<Enrollment>().CountAsync(e =>
                e.StudentId == studentId && e.CourseId == prerequisiteId && e.Grade >= PassMark);

            if (passed == 0)
            {
                var prerequisite = await _unitOfWork.Repository<Course>().GetByIdAsync(prerequisiteId, NoIncludes);
                return (false, $"You have not completed the prerequisite course {prerequisite?.Code}.");
            }
        }

        await _unitOfWork.Repository<Enrollment>().AddAsync(new Enrollment
        {
            StudentId = student.Id,
            CourseId = courseId,
            SemesterId = semester.Id,
            EnrollmentDate = DateTime.UtcNow
        });

        var saved = await _unitOfWork.CompleteAsync() > 0;
        return saved ? (true, null) : (false, "Unable to save registration. Please try again.");
    }

    public async Task<(bool Success, string? Error)> DropAsync(string userId, Guid courseId)
    {
        var student = await GetStudentAsync(userId);
        if (student == null) return (false, "Student profile not found.");

        var semester = await GetActiveSemesterAsync();
        if (semester == null) return (false, "No semester is currently open for registration.");

        var studentId = student.Id;
        var semesterId = semester.Id;

        var enrollment = (await _unitOfWork.Repository<Enrollment>().FindAsync(e =>
            e.StudentId == studentId && e.CourseId == courseId && e.SemesterId == semesterId)).FirstOrDefault();

        if (enrollment == null) return (false, "Enrollment record not found for this course.");

        // Graded courses cannot be dropped
        if (enrollment.Grade != null) return (false, "Cannot drop a course that has already been graded.");

        _unitOfWork.Repository<Enrollment>().Remove(enrollment);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }

    // ===================== TRANSCRIPT =====================
    public async Task<IEnumerable<Semester>> GetSemestersAsync()
    {
        var semesters = await _unitOfWork.Repository<Semester>().FindAsync(s => true);
        return semesters.OrderByDescending(s => s.StartDate).ToList();
    }

    public async Task<StudentGradesDto?> GetMyGradesAsync(string userId, Guid? semesterId)
    {
        var student = await GetStudentAsync(userId);
        if (student == null) return null;

        var studentId = student.Id;
        var all = (await _unitOfWork.Repository<Enrollment>()
            .FindAsync(e => e.StudentId == studentId, "Course.AssignedFaculty.User", "Semester")).ToList();

        // CPA is weighted by credits across all graded courses (independent of the semester filter)
        var graded = all.Where(e => e.Grade != null && e.Course != null).ToList();
        var gradedCredits = graded.Sum(e => e.Course!.Credits);

        double? cpa = gradedCredits > 0
            ? Math.Round(graded.Sum(e => e.Grade!.Value * e.Course!.Credits) / gradedCredits, 2)
            : null;

        var passedCredits = graded.Where(e => e.Grade >= PassMark).Sum(e => e.Course!.Credits);

        var rows = all
            .Where(e => semesterId == null || e.SemesterId == semesterId)
            .OrderByDescending(e => e.Semester?.StartDate)
            .ThenBy(e => e.Course?.Code)
            .Select(e => new GradeRowDto
            {
                SemesterName = e.Semester?.Name ?? string.Empty,
                CourseCode = e.Course?.Code ?? string.Empty,
                CourseTitle = e.Course?.Title ?? string.Empty,
                Credits = e.Course?.Credits ?? 0,
                LecturerName = FullName(e.Course?.AssignedFaculty?.User, string.Empty),
                Grade = e.Grade
            })
            .ToList();

        return new StudentGradesDto
        {
            SemesterId = semesterId,
            PassedCredits = passedCredits,
            Cpa = cpa,
            GradedCourseCount = graded.Count,
            Rows = rows
        };
    }
}