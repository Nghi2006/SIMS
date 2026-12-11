using Microsoft.AspNetCore.Identity;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Application.Services;

public class StudentService : IStudentService
{
    private const string StudentRole = "Student";

    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;

    public StudentService(IUnitOfWork unitOfWork, UserManager<AppUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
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

    // ===== Filtered and paginated student list =====
    public async Task<PagedResult<StudentDto>> GetStudentsAsync(StudentFilter filter)
    {
        var search = filter.Search?.Trim();
        var departmentId = filter.DepartmentId;

        Expression<Func<Student, bool>> predicate = s =>
            (departmentId == null || s.DepartmentId == departmentId) &&
            (string.IsNullOrEmpty(search)
                || s.StudentId.Contains(search)
                || (s.User != null &&
                    ((s.User.FirstName + " " + s.User.LastName).Contains(search)
                     || (s.User.Email != null && s.User.Email.Contains(search)))));

        var page = await _unitOfWork.Repository<Student>().GetPagedAsync(
            predicate,
            q => q.OrderBy(s => s.StudentId),
            filter.Page,
            filter.PageSize,
            "User", "Department");

        return new PagedResult<StudentDto>
        {
            Items = page.Items.Select(s => new StudentDto
            {
                Id = s.Id,
                StudentId = s.StudentId,
                FirstName = s.User?.FirstName ?? string.Empty,
                LastName = s.User?.LastName ?? string.Empty,
                Email = s.User?.Email ?? string.Empty,
                DateOfBirth = s.DateOfBirth,
                Address = s.Address,
                DepartmentId = s.DepartmentId,
                DepartmentName = s.Department?.Name ?? string.Empty
            }).ToList(),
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

    public async Task<UpdateStudentDto?> GetForEditAsync(Guid id)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(id, "User");
        if (student == null) return null;

        return new UpdateStudentDto
        {
            Id = student.Id,
            StudentId = student.StudentId,
            Email = student.User?.Email ?? string.Empty,
            FirstName = student.User?.FirstName ?? string.Empty,
            LastName = student.User?.LastName ?? string.Empty,
            PhoneNumber = student.User?.PhoneNumber,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            DepartmentId = student.DepartmentId
        };
    }

    // ===== Create Student (creates login account + student profile) =====
    public async Task<(bool Success, string? Error)> CreateAsync(CreateStudentDto dto)
    {
        var code = dto.StudentId.Trim().ToUpperInvariant();
        var departmentId = dto.DepartmentId!.Value;
        var dateOfBirth = dto.DateOfBirth!.Value;

        if (dateOfBirth.Date >= DateTime.Today || dateOfBirth.Year < 1900)
            return (false, "Invalid date of birth.");

        // Auto-generate email from student ID if left blank
        var email = string.IsNullOrWhiteSpace(dto.Email)
            ? $"{code.ToLowerInvariant()}@sims.com"
            : dto.Email.Trim();

        if (await _unitOfWork.Repository<Student>().CountAsync(s => s.StudentId == code) > 0)
            return (false, "Student ID already exists.");

        if (await _userManager.FindByEmailAsync(email) != null)
            return (false, "Email is already in use.");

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

        var roleResult = await _userManager.AddToRoleAsync(user, StudentRole);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return (false, JoinErrors(roleResult));
        }

        try
        {
            await _unitOfWork.Repository<Student>().AddAsync(new Student
            {
                UserId = user.Id,
                StudentId = code,
                DateOfBirth = dateOfBirth,
                Address = dto.Address?.Trim() ?? string.Empty,
                EnrollmentDate = DateTime.UtcNow,
                DepartmentId = departmentId
            });
            await _unitOfWork.CompleteAsync();
        }
        catch
        {
            // Rollback: delete the newly created account so no orphaned account remains without a profile
            await _userManager.DeleteAsync(user);
            return (false, "Unable to save student profile. Please try again.");
        }

        return (true, null);
    }

    // ===== Update =====
    public async Task<(bool Success, string? Error)> UpdateAsync(UpdateStudentDto dto)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(dto.Id, "User");
        if (student == null) return (false, "Student not found.");

        var departmentId = dto.DepartmentId!.Value;
        var dateOfBirth = dto.DateOfBirth!.Value;

        if (dateOfBirth.Date >= DateTime.Today || dateOfBirth.Year < 1900)
            return (false, "Invalid date of birth.");

        if (await _unitOfWork.Repository<Department>().CountAsync(d => d.Id == departmentId) == 0)
            return (false, "Selected department does not exist.");

        if (student.User != null)
        {
            student.User.FirstName = dto.FirstName.Trim();
            student.User.LastName = dto.LastName.Trim();
            student.User.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();

            var userResult = await _userManager.UpdateAsync(student.User);
            if (!userResult.Succeeded) return (false, JoinErrors(userResult));
        }

        student.DateOfBirth = dateOfBirth;
        student.Address = dto.Address?.Trim() ?? string.Empty;
        student.DepartmentId = departmentId;
        student.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Student>().Update(student);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }

    // ===== Delete (soft delete + lock login account) =====
    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(id, "User");
        if (student == null) return (false, "Student not found.");

        if (student.User != null)
        {
            // Lock the account so this student can no longer sign in
            student.User.IsActive = false;
            await _userManager.UpdateAsync(student.User);
            await _userManager.SetLockoutEnabledAsync(student.User, true);
            await _userManager.SetLockoutEndDateAsync(student.User, DateTimeOffset.MaxValue);
        }

        // Soft delete: preserve academic history, only hide from active lists
        student.IsDeleted = true;
        student.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Student>().Update(student);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }
}