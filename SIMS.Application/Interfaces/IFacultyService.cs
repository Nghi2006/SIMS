using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IFacultyService
{
    Task<IEnumerable<Semester>> GetSemestersAsync();

    // Các lớp (môn học) mà giảng viên đang phụ trách trong một học kỳ.
    // semesterId = null thì dùng học kỳ đang diễn ra.
    Task<TeachingClassesDto> GetTeachingClassesAsync(string userId, Guid? semesterId, string? search);

    // Danh sách sinh viên của một lớp. Trả về null nếu môn học không thuộc giảng viên này.
    Task<ClassDetailDto?> GetClassDetailAsync(string userId, Guid courseId, ClassFilter filter);

    // Lưu điểm. Chỉ lưu được cho môn học do chính giảng viên này phụ trách.
    Task<(bool Success, string? Error)> SaveGradesAsync(
        string userId, Guid courseId, Guid semesterId, IEnumerable<GradeInputDto> grades);
}