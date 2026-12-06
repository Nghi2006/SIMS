using SIMS.Application.DTOs;
using SIMS.Domain.Common;

namespace SIMS.Application.Interfaces;

public interface IDepartmentService
{
    Task<PagedResult<DepartmentDto>> GetDepartmentsAsync(DepartmentFilter filter);
    Task<DepartmentDetailDto?> GetDepartmentDetailAsync(Guid id);
    Task<UpdateDepartmentDto?> GetForEditAsync(Guid id);

    // Success = false kèm thông báo lỗi để controller hiển thị cho người dùng
    Task<(bool Success, string? Error)> CreateAsync(CreateDepartmentDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(UpdateDepartmentDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}