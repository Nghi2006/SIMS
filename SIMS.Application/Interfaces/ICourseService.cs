using SIMS.Application.DTOs;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface ICourseService
{
    // ===== Existing (keep signatures unchanged) =====
    Task<IEnumerable<CourseDto>> GetAllCoursesAsync();
    Task<Course?> GetCourseByIdAsync(Guid id);
    Task<bool> CreateCourseAsync(CreateCourseDto dto);
    Task<bool> UpdateCourseAsync(UpdateCourseDto dto);
    Task<bool> DeleteCourseAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();
    Task<IEnumerable<Faculty>> GetFacultiesAsync();

    // ===== New =====
    Task<PagedResult<CourseDto>> GetCoursesAsync(CourseFilter filter);
    Task<bool> HasEnrollmentsAsync(Guid courseId);
    Task<(bool Succeeded, string ErrorMessage)> AssignStudentToCourseAsync(Guid studentId, Guid courseId);
}