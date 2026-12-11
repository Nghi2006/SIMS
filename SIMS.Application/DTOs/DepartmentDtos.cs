using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class DepartmentFilter
{
    public string? Search { get; set; }     // Search by department code or name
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
    [Required(ErrorMessage = "Please enter the department code")]
    [StringLength(10, ErrorMessage = "Department code cannot exceed 10 characters")]
    [Display(Name = "Department Code")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the department name")]
    [StringLength(100, ErrorMessage = "Department name cannot exceed 100 characters")]
    [Display(Name = "Department Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}

public class UpdateDepartmentDto : CreateDepartmentDto
{
    public Guid Id { get; set; }
}

// A single row in the department's lecturers / students / courses list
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