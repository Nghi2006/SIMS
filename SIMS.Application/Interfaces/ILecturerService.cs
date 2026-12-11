using SIMS.Application.DTOs;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface ILecturerService
{
    Task<PagedResult<LecturerDto>> GetLecturersAsync(LecturerFilter filter);
    Task<LecturerDetailDto?> GetLecturerDetailAsync(Guid id);
    Task<UpdateLecturerDto?> GetForEditAsync(Guid id);
    Task<IEnumerable<Department>> GetDepartmentsAsync();

    // Success = false kèm thông báo lỗi để controller hiển thị cho người dùng
    Task<(bool Success, string? Error)> CreateAsync(CreateLecturerDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(UpdateLecturerDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}