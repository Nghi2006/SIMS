using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Application.Services;

public class CourseService : ICourseService
{
    private readonly IUnitOfWork _unitOfWork;

    // Related data to eager-load for displaying department name and faculty name
    private static readonly string[] CourseIncludes = { "Department", "AssignedFaculty.User" };

    public CourseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // ===== Map Course -> CourseDto (shared across all list queries) =====
    private static string GetFacultyName(Faculty? faculty)
    {
        if (faculty?.User == null) return "Unassigned";
        var name = $"{faculty.User.FirstName} {faculty.User.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? "Unassigned" : name;
    }

    private static CourseDto ToDto(Course c) => new CourseDto
    {
        Id = c.Id,
        Code = c.Code,
        Title = c.Title,
        Credits = c.Credits,
        DepartmentName = c.Department?.Name ?? "N/A",
        AssignedFacultyName = GetFacultyName(c.AssignedFaculty)
    };

    public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync()
    {
        var courses = await _unitOfWork.Repository<Course>().FindAsync(c => true, CourseIncludes);
        return courses.OrderBy(c => c.Code).Select(ToDto).ToList();
    }

    // ===== Filtered and paginated list =====
    public async Task<PagedResult<CourseDto>> GetCoursesAsync(CourseFilter filter)
    {
        var search = filter.Search?.Trim();
        var departmentId = filter.DepartmentId;
        var facultyId = filter.FacultyId;

        Expression<Func<Course, bool>> predicate = c =>
            (string.IsNullOrEmpty(search) || c.Code.Contains(search) || c.Title.Contains(search)) &&
            (departmentId == null || c.DepartmentId == departmentId) &&
            (facultyId == null || c.AssignedFacultyId == facultyId);

        var page = await _unitOfWork.Repository<Course>().GetPagedAsync(
            predicate,
            q => q.OrderBy(c => c.Code),
            filter.Page,
            filter.PageSize,
            CourseIncludes);

        return new PagedResult<CourseDto>
        {
            Items = page.Items.Select(ToDto).ToList(),
            TotalCount = page.TotalCount,
            Page = page.Page,
            PageSize = page.PageSize
        };
    }

    public async Task<Course?> GetCourseByIdAsync(Guid id)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(id, CourseIncludes);
    }

    public async Task<bool> CreateCourseAsync(CreateCourseDto dto)
    {
        var code = dto.Code.Trim();

        // Prevent duplicate course codes
        var duplicates = await _unitOfWork.Repository<Course>().CountAsync(c => c.Code == code);
        if (duplicates > 0) return false;

        var course = new Course
        {
            Code = code,
            Title = dto.Title,
            Description = dto.Description,
            Credits = dto.Credits,
            DepartmentId = dto.DepartmentId,
            AssignedFacultyId = dto.AssignedFacultyId,
            PrerequisiteCourseId = dto.PrerequisiteCourseId
        };

        await _unitOfWork.Repository<Course>().AddAsync(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateCourseAsync(UpdateCourseDto dto)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(dto.Id);
        if (course == null) return false;

        course.Title = dto.Title;
        course.Description = dto.Description;
        course.Credits = dto.Credits;
        course.DepartmentId = dto.DepartmentId;
        course.AssignedFacultyId = dto.AssignedFacultyId;
        course.PrerequisiteCourseId = dto.PrerequisiteCourseId;
        course.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    // Check whether the course already has enrolled students
    public async Task<bool> HasEnrollmentsAsync(Guid courseId)
    {
        var count = await _unitOfWork.Repository<Enrollment>().CountAsync(e => e.CourseId == courseId);
        return count > 0;
    }

    public async Task<bool> DeleteCourseAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        if (course == null) return false;

        // Do not delete courses with enrolled students (preserves academic records)
        if (await HasEnrollmentsAsync(id)) return false;

        // Soft delete: mark IsDeleted instead of permanently removing from storage
        course.IsDeleted = true;
        course.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return await _unitOfWork.Repository<Department>().GetAllAsync();
    }

    // Include User so the UI can display lecturer full names in dropdown lists
    public async Task<IEnumerable<Faculty>> GetFacultiesAsync()
    {
        return await _unitOfWork.Repository<Faculty>().FindAsync(f => true, "User", "Department");
    }

    // ===== Assign a student to a course (Administrator action) =====
    public async Task<(bool Succeeded, string ErrorMessage)> AssignStudentToCourseAsync(Guid studentId, Guid courseId)
    {
        var studentRepo = _unitOfWork.Repository<Student>();
        var courseRepo = _unitOfWork.Repository<Course>();
        var semesterRepo = _unitOfWork.Repository<Semester>();
        var enrollmentRepo = _unitOfWork.Repository<Enrollment>();

        var student = await studentRepo.GetByIdAsync(studentId);
        if (student == null || student.IsDeleted)
            return (false, "Selected student does not exist.");

        var course = await courseRepo.GetByIdAsync(courseId);
        if (course == null || course.IsDeleted)
            return (false, "Selected course does not exist.");

        // 1. Validate academic program (Department matching)
        if (student.DepartmentId != course.DepartmentId)
            return (false, "Academic program mismatch: Student belongs to a different department than this course.");

        // 2. Retrieve the active semester
        var semesters = await semesterRepo.GetAllAsync();
        var currentSemester = semesters.FirstOrDefault(s => s.IsActive) ?? semesters.FirstOrDefault();
        if (currentSemester == null)
            return (false, "No active semester configured in the system.");

        var allEnrollments = (await enrollmentRepo.GetAllAsync()).ToList();

        // 3. Prevent duplicate enrollment in the active semester
        bool alreadyEnrolled = allEnrollments.Any(e =>
            e.StudentId == studentId &&
            e.CourseId == courseId &&
            e.SemesterId == currentSemester.Id &&
            !e.IsDeleted);
        if (alreadyEnrolled)
            return (false, "Student is already assigned to this course in the current semester.");

        // 4. Validate prerequisite course completion (minimum grade 5.0)
        if (course.PrerequisiteCourseId.HasValue)
        {
            bool passedPrereq = allEnrollments.Any(e =>
                e.StudentId == studentId &&
                e.CourseId == course.PrerequisiteCourseId.Value &&
                e.Grade.HasValue && e.Grade.Value >= 5.0);
            if (!passedPrereq)
                return (false, "Student has not passed the required prerequisite course (minimum grade 5.0).");
        }

        // 5. Create and persist the new enrollment record to enrollments.csv
        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            SemesterId = currentSemester.Id
        };

        await enrollmentRepo.AddAsync(enrollment);
        await _unitOfWork.CompleteAsync();

        return (true, string.Empty);
    }
}