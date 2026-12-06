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

    // Dữ liệu liên quan cần lấy kèm để hiển thị tên khoa và tên giảng viên
    private static readonly string[] CourseIncludes = { "Department", "AssignedFaculty.User" };

    public CourseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // ===== Chuyển Course -> CourseDto (dùng chung cho mọi danh sách) =====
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

    // ===== Mới: danh sách có bộ lọc và phân trang =====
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

        // Không cho trùng mã môn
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

    // Mới: kiểm tra môn đã có sinh viên đăng ký chưa
    public async Task<bool> HasEnrollmentsAsync(Guid courseId)
    {
        var count = await _unitOfWork.Repository<Enrollment>().CountAsync(e => e.CourseId == courseId);
        return count > 0;
    }

    public async Task<bool> DeleteCourseAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        if (course == null) return false;

        // Không xóa môn đã có sinh viên đăng ký (bảo toàn kết quả học tập)
        if (await HasEnrollmentsAsync(id)) return false;

        // Xóa mềm: đánh dấu IsDeleted thay vì xóa hẳn khỏi database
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

    // Lấy kèm User để giao diện hiển thị được tên giảng viên trong danh sách chọn
    public async Task<IEnumerable<Faculty>> GetFacultiesAsync()
    {
        return await _unitOfWork.Repository<Faculty>().FindAsync(f => true, "User", "Department");
    }
}