using Microsoft.AspNetCore.Identity;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Application.Services;

public class LecturerService : ILecturerService
{
    private const string FacultyRole = "Faculty";
    private static readonly string[] NoIncludes = Array.Empty<string>();

    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;

    public LecturerService(IUnitOfWork unitOfWork, UserManager<AppUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    private static string FullName(AppUser? user, string fallback)
    {
        if (user == null) return fallback;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? fallback : name;
    }

    // Translate Identity password/email errors into user-friendly messages
    private static string TranslateIdentityError(IdentityError error) => error.Code switch
    {
        "PasswordTooShort" => "Password is too short (minimum 6 characters).",
        "PasswordRequiresDigit" => "Password must contain at least one digit.",
        "PasswordRequiresLower" => "Password must contain at least one lowercase letter.",
        "PasswordRequiresUpper" => "Password must contain at least one uppercase letter.",
        "PasswordRequiresNonAlphanumeric" => "Password must contain at least one special character (e.g., @, #, !).",
        "DuplicateUserName" or "DuplicateEmail" => "Email is already in use.",
        "InvalidEmail" or "InvalidUserName" => "Invalid email address.",
        _ => error.Description
    };

    private static string JoinErrors(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(TranslateIdentityError));

    // ===== Filtered and paginated lecturer list =====
    public async Task<PagedResult<LecturerDto>> GetLecturersAsync(LecturerFilter filter)
    {
        var search = filter.Search?.Trim();
        var departmentId = filter.DepartmentId;

        Expression<Func<Faculty, bool>> predicate = f =>
            (departmentId == null || f.DepartmentId == departmentId) &&
            (string.IsNullOrEmpty(search)
                || f.FacultyId.Contains(search)
                || (f.User != null &&
                    ((f.User.FirstName + " " + f.User.LastName).Contains(search)
                     || (f.User.Email != null && f.User.Email.Contains(search)))));

        var page = await _unitOfWork.Repository<Faculty>().GetPagedAsync(
            predicate,
            q => q.OrderBy(f => f.FacultyId),
            filter.Page,
            filter.PageSize,
            "User", "Department");

        // Count assigned courses for each lecturer on the current page
        var items = new List<LecturerDto>();
        foreach (var f in page.Items)
        {
            var id = f.Id;
            items.Add(new LecturerDto
            {
                Id = f.Id,
                FacultyCode = f.FacultyId,
                FullName = FullName(f.User, f.FacultyId),
                Email = f.User?.Email ?? string.Empty,
                Title = f.Title,
                DepartmentName = f.Department?.Name ?? string.Empty,
                CourseCount = await _unitOfWork.Repository<Course>().CountAsync(c => c.AssignedFacultyId == id)
            });
        }

        return new PagedResult<LecturerDto>
        {
            Items = items,
            TotalCount = page.TotalCount,
            Page = page.Page,
            PageSize = page.PageSize
        };
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        var departments = await _unitOfWork.Repository<Department>().FindAsync(d => true);
        return departments.OrderBy(d => d.Name).ToList();
    }

    // ===== Details =====
    public async Task<LecturerDetailDto?> GetLecturerDetailAsync(Guid id)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(id, "User", "Department");
        if (faculty == null) return null;

        var courses = await _unitOfWork.Repository<Course>()
            .FindAsync(c => c.AssignedFacultyId == id, "Department");

        return new LecturerDetailDto
        {
            Id = faculty.Id,
            FacultyCode = faculty.FacultyId,
            FullName = FullName(faculty.User, faculty.FacultyId),
            Email = faculty.User?.Email ?? string.Empty,
            PhoneNumber = faculty.User?.PhoneNumber,
            Title = faculty.Title,
            HireDate = faculty.HireDate,
            DepartmentName = faculty.Department?.Name ?? string.Empty,
            Courses = courses.OrderBy(c => c.Code).Select(c => new LecturerCourseDto
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Credits = c.Credits,
                DepartmentName = c.Department?.Name ?? string.Empty
            }).ToList()
        };
    }

    public async Task<UpdateLecturerDto?> GetForEditAsync(Guid id)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(id, "User");
        if (faculty == null) return null;

        return new UpdateLecturerDto
        {
            Id = faculty.Id,
            Email = faculty.User?.Email ?? string.Empty,
            FirstName = faculty.User?.FirstName ?? string.Empty,
            LastName = faculty.User?.LastName ?? string.Empty,
            PhoneNumber = faculty.User?.PhoneNumber,
            FacultyCode = faculty.FacultyId,
            Title = faculty.Title,
            HireDate = faculty.HireDate,
            DepartmentId = faculty.DepartmentId
        };
    }

    // ===== Create Lecturer (creates login account + faculty profile) =====
    public async Task<(bool Success, string? Error)> CreateAsync(CreateLecturerDto dto)
    {
        var email = dto.Email.Trim();
        var code = dto.FacultyCode.Trim().ToUpperInvariant();
        var departmentId = dto.DepartmentId!.Value;

        if (await _userManager.FindByEmailAsync(email) != null)
            return (false, "Email is already in use.");

        if (await _unitOfWork.Repository<Faculty>().CountAsync(f => f.FacultyId == code) > 0)
            return (false, "Faculty ID already exists.");

        if (await _unitOfWork.Repository<Department>().CountAsync(d => d.Id == departmentId) == 0)
            return (false, "Selected department does not exist.");

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim(),
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded) return (false, JoinErrors(createResult));

        var roleResult = await _userManager.AddToRoleAsync(user, FacultyRole);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return (false, JoinErrors(roleResult));
        }

        try
        {
            await _unitOfWork.Repository<Faculty>().AddAsync(new Faculty
            {
                UserId = user.Id,
                FacultyId = code,
                Title = dto.Title?.Trim() ?? string.Empty,
                HireDate = dto.HireDate,
                DepartmentId = departmentId
            });
            await _unitOfWork.CompleteAsync();
        }
        catch
        {
            // Rollback: delete the newly created account so no orphaned account remains without a profile
            await _userManager.DeleteAsync(user);
            return (false, "Unable to save faculty profile. Please try again.");
        }

        return (true, null);
    }

    // ===== Update =====
    public async Task<(bool Success, string? Error)> UpdateAsync(UpdateLecturerDto dto)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(dto.Id, "User");
        if (faculty == null) return (false, "Lecturer not found.");

        var code = dto.FacultyCode.Trim().ToUpperInvariant();
        var departmentId = dto.DepartmentId!.Value;

        if (await _unitOfWork.Repository<Faculty>().CountAsync(f => f.FacultyId == code && f.Id != dto.Id) > 0)
            return (false, "Faculty ID already exists.");

        if (await _unitOfWork.Repository<Department>().CountAsync(d => d.Id == departmentId) == 0)
            return (false, "Selected department does not exist.");

        if (faculty.User != null)
        {
            faculty.User.FirstName = dto.FirstName.Trim();
            faculty.User.LastName = dto.LastName.Trim();
            faculty.User.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();

            var userResult = await _userManager.UpdateAsync(faculty.User);
            if (!userResult.Succeeded) return (false, JoinErrors(userResult));
        }

        faculty.FacultyId = code;
        faculty.Title = dto.Title?.Trim() ?? string.Empty;
        faculty.HireDate = dto.HireDate;
        faculty.DepartmentId = departmentId;
        faculty.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Faculty>().Update(faculty);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }

    // ===== Delete (soft delete + lock login account) =====
    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(id, "User");
        if (faculty == null) return (false, "Lecturer not found.");

        var courseCount = await _unitOfWork.Repository<Course>().CountAsync(c => c.AssignedFacultyId == id);
        if (courseCount > 0)
        {
            return (false,
                $"This lecturer is assigned to {courseCount} courses. Please reassign them to another lecturer before deleting.");
        }

        if (faculty.User != null)
        {
            // Lock the account so this user can no longer sign in
            faculty.User.IsActive = false;
            await _userManager.UpdateAsync(faculty.User);
            await _userManager.SetLockoutEnabledAsync(faculty.User, true);
            await _userManager.SetLockoutEndDateAsync(faculty.User, DateTimeOffset.MaxValue);
        }

        faculty.IsDeleted = true;
        faculty.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Faculty>().Update(faculty);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }
}