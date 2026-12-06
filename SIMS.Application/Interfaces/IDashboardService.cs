using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardDto> GetAdminDashboardAsync();

    // Trả về null nếu tài khoản chưa có hồ sơ giảng viên / sinh viên tương ứng
    Task<FacultyDashboardDto?> GetFacultyDashboardAsync(string userId);
    Task<StudentDashboardDto?> GetStudentDashboardAsync(string userId);
}