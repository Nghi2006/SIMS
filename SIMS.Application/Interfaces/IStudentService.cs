using SIMS.Application.DTOs;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IStudentService
{
    Task<PagedResult<StudentDto>> GetStudentsAsync(StudentFilter filter);
    Task<UpdateStudentDto?> GetForEditAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();

    // Success = false kèm thông báo lỗi để controller hiển thị cho người dùng
    Task<(bool Success, string? Error)> CreateAsync(CreateStudentDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(UpdateStudentDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}