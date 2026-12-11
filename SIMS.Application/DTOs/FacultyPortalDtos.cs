using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

// Filter for the student roster in a class
public class ClassFilter
{
    public Guid? SemesterId { get; set; }
    public string? Search { get; set; }     // Student ID, full name, or email
    public string? Status { get; set; }     // "graded" = graded, "ungraded" = ungraded
}

public class TeachingClassDto
{
    public Guid CourseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int UngradedCount { get; set; }
}

public class TeachingClassesDto
{
    public Guid? SemesterId { get; set; }
    public string? SemesterName { get; set; }
    public List<TeachingClassDto> Classes { get; set; } = new();
}

public class ClassStudentDto
{
    public Guid EnrollmentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public double? Grade { get; set; }
}

public class ClassDetailDto
{
    public Guid CourseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;

    public Guid? SemesterId { get; set; }
    public string? SemesterName { get; set; }

    // Class totals (independent of filters)
    public int TotalStudents { get; set; }
    public int UngradedCount { get; set; }

    // Filtered student list
    public List<ClassStudentDto> Students { get; set; } = new();
}

public class GradeInputDto
{
    [Required]
    public Guid EnrollmentId { get; set; }

    [Range(0, 10, ErrorMessage = "Grade must be between 0 and 10")]
    public double? Grade { get; set; }
}