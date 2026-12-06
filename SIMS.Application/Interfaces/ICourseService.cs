using SIMS.Application.DTOs;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface ICourseService
{
    // ===== Hi?n có (gi? nguyên ch? ký) =====
    Task<IEnumerable<CourseDto>> GetAllCoursesAsync();
    Task<Course?> GetCourseByIdAsync(Guid id);
    Task<bool> CreateCourseAsync(CreateCourseDto dto);
    Task<bool> UpdateCourseAsync(UpdateCourseDto dto);
    Task<bool> DeleteCourseAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();
    Task<IEnumerable<Faculty>> GetFacultiesAsync();

    // ===== M?i =====
    Task<PagedResult<CourseDto>> GetCoursesAsync(CourseFilter filter);
    Task<bool> HasEnrollmentsAsync(Guid courseId);
}