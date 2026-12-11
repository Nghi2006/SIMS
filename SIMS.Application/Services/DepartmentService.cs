using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using System.Linq.Expressions;

namespace SIMS.Application.Services;

public class DepartmentService : IDepartmentService
{
    private const int DetailLimit = 50;                       // Maximum number of rows per list on the details page
    private static readonly string[] NoIncludes = Array.Empty<string>();

    private readonly IUnitOfWork _unitOfWork;

    public DepartmentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    private static string FullName(AppUser? user, string fallback)
    {
        if (user == null) return fallback;
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? fallback : name;
    }

    // ===== Searchable and paginated department list =====
    public async Task<PagedResult<DepartmentDto>> GetDepartmentsAsync(DepartmentFilter filter)
    {
        var search = filter.Search?.Trim();

        Expression<Func<Department, bool>> predicate = d =>
            string.IsNullOrEmpty(search) || d.Code.Contains(search) || d.Name.Contains(search);

        var page = await _unitOfWork.Repository<Department>().GetPagedAsync(
            predicate,
            q => q.OrderBy(d => d.Code),
            filter.Page,
            filter.PageSize);

        // Count students, faculty, and courses for each department on the current page (at most PageSize departments)
        var items = new List<DepartmentDto>();
        foreach (var d in page.Items)
        {
            var id = d.Id;
            items.Add(new DepartmentDto
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                Description = d.Description,
                StudentCount = await _unitOfWork.Repository<Student>().CountAsync(s => s.DepartmentId == id),
                FacultyCount = await _unitOfWork.Repository<Faculty>().CountAsync(f => f.DepartmentId == id),
                CourseCount = await _unitOfWork.Repository<Course>().CountAsync(c => c.DepartmentId == id)
            });
        }

        return new PagedResult<DepartmentDto>
        {
            Items = items,
            TotalCount = page.TotalCount,
            Page = page.Page,
            PageSize = page.PageSize
        };
    }

    // ===== Department details: lists of lecturers, students, and courses =====
    public async Task<DepartmentDetailDto?> GetDepartmentDetailAsync(Guid id)
    {
        var dept = await _unitOfWork.Repository<Department>().GetByIdAsync(id, NoIncludes);
        if (dept == null) return null;

        var lecturers = await _unitOfWork.Repository<Faculty>().GetPagedAsync(
            f => f.DepartmentId == id, q => q.OrderBy(f => f.FacultyId), 1, DetailLimit, "User");

        var students = await _unitOfWork.Repository<Student>().GetPagedAsync(
            s => s.DepartmentId == id, q => q.OrderBy(s => s.StudentId), 1, DetailLimit, "User");

        var courses = await _unitOfWork.Repository<Course>().GetPagedAsync(
            c => c.DepartmentId == id, q => q.OrderBy(c => c.Code), 1, DetailLimit, "AssignedFaculty.User");

        return new DepartmentDetailDto
        {
            Id = dept.Id,
            Code = dept.Code,
            Name = dept.Name,
            Description = dept.Description,
            FacultyCount = lecturers.TotalCount,
            StudentCount = students.TotalCount,
            CourseCount = courses.TotalCount,
            Lecturers = lecturers.Items.Select(f => new DepartmentMemberDto
            {
                Id = f.Id,
                Code = f.FacultyId,
                Name = FullName(f.User, f.FacultyId),
                Extra = f.Title
            }).ToList(),
            Students = students.Items.Select(s => new DepartmentMemberDto
            {
                Id = s.Id,
                Code = s.StudentId,
                Name = FullName(s.User, s.StudentId),
                Extra = s.User?.Email
            }).ToList(),
            Courses = courses.Items.Select(c => new DepartmentMemberDto
            {
                Id = c.Id,
                Code = c.Code,
                Name = c.Title,
                Extra = c.AssignedFaculty?.User == null ? null : FullName(c.AssignedFaculty.User, string.Empty)
            }).ToList()
        };
    }

    public async Task<UpdateDepartmentDto?> GetForEditAsync(Guid id)
    {
        var dept = await _unitOfWork.Repository<Department>().GetByIdAsync(id, NoIncludes);
        if (dept == null) return null;

        return new UpdateDepartmentDto
        {
            Id = dept.Id,
            Code = dept.Code,
            Name = dept.Name,
            Description = dept.Description
        };
    }

    // ===== Create / Update / Delete =====
    public async Task<(bool Success, string? Error)> CreateAsync(CreateDepartmentDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant();

        if (await _unitOfWork.Repository<Department>().CountAsync(d => d.Code == code) > 0)
            return (false, "Department code already exists.");

        var department = new Department
        {
            Code = code,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty
        };

        await _unitOfWork.Repository<Department>().AddAsync(department);
        var saved = await _unitOfWork.CompleteAsync() > 0;
        return saved ? (true, null) : (false, "Unable to save department. Please try again.");
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(UpdateDepartmentDto dto)
    {
        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(dto.Id, NoIncludes);
        if (department == null) return (false, "Department not found.");

        var code = dto.Code.Trim().ToUpperInvariant();
        if (await _unitOfWork.Repository<Department>().CountAsync(d => d.Code == code && d.Id != dto.Id) > 0)
            return (false, "Department code already exists.");

        department.Code = code;
        department.Name = dto.Name.Trim();
        department.Description = dto.Description?.Trim() ?? string.Empty;
        department.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Department>().Update(department);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(id, NoIncludes);
        if (department == null) return (false, "Department not found.");

        // Departments with associated records cannot be deleted
        var students = await _unitOfWork.Repository<Student>().CountAsync(s => s.DepartmentId == id);
        var faculties = await _unitOfWork.Repository<Faculty>().CountAsync(f => f.DepartmentId == id);
        var courses = await _unitOfWork.Repository<Course>().CountAsync(c => c.DepartmentId == id);

        if (students + faculties + courses > 0)
        {
            return (false,
                $"Cannot delete department because it still has {students} students, {faculties} faculty members, and {courses} courses.");
        }

        // Soft delete
        department.IsDeleted = true;
        department.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Department>().Update(department);
        await _unitOfWork.CompleteAsync();
        return (true, null);
    }
}