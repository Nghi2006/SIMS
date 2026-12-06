using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class DepartmentFilter
{
    public string? Search { get; set; }     // tìm theo mã hoặc tên khoa
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class DepartmentDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int CourseCount { get; set; }
}

public class CreateDepartmentDto
{
    [Required(ErrorMessage = "Vui lòng nhập mã khoa")]
    [StringLength(10, ErrorMessage = "Mã khoa tối đa 10 ký tự")]
    [Display(Name = "Mã khoa")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên khoa")]
    [StringLength(100, ErrorMessage = "Tên khoa tối đa 100 ký tự")]
    [Display(Name = "Tên khoa")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }
}

public class UpdateDepartmentDto : CreateDepartmentDto
{
    public Guid Id { get; set; }
}

// Một dòng trong danh sách giảng viên / sinh viên / môn học của khoa
public class DepartmentMemberDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Extra { get; set; }
}

public class DepartmentDetailDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int CourseCount { get; set; }

    public List<DepartmentMemberDto> Lecturers { get; set; } = new();
    public List<DepartmentMemberDto> Students { get; set; } = new();
    public List<DepartmentMemberDto> Courses { get; set; } = new();
}