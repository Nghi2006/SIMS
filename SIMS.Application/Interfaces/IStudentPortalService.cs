using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IStudentPortalService
{
    Task<StudentProfileDto?> GetProfileAsync(string userId);

    // Lưu đường dẫn ảnh đại diện (null = xóa ảnh). Trả về đường dẫn ảnh cũ để controller xóa file.
    Task<(bool Success, string? PreviousPath)> UpdateAvatarAsync(string userId, string? avatarPath);

    // Danh sách môn học thuộc khoa của sinh viên, có lọc và phân trang
    Task<RegistrationPageDto?> GetRegistrationAsync(string userId, RegistrationFilter filter);

    Task<(bool Success, string? Error)> EnrollAsync(string userId, Guid courseId);
    Task<(bool Success, string? Error)> DropAsync(string userId, Guid courseId);

    Task<IEnumerable<Semester>> GetSemestersAsync();
    Task<StudentGradesDto?> GetMyGradesAsync(string userId, Guid? semesterId);
}