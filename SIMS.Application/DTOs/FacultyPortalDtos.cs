using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

// Bộ lọc danh sách sinh viên trong một lớp
public class ClassFilter
{
    public Guid? SemesterId { get; set; }
    public string? Search { get; set; }     // mã SV, họ tên hoặc email
    public string? Status { get; set; }     // "graded" = đã có điểm, "ungraded" = chưa có điểm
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

    // Tổng của cả lớp (không phụ thuộc bộ lọc)
    public int TotalStudents { get; set; }
    public int UngradedCount { get; set; }

    // Danh sách sau khi lọc
    public List<ClassStudentDto> Students { get; set; } = new();
}

public class GradeInputDto
{
    [Required]
    public Guid EnrollmentId { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm phải nằm trong khoảng từ 0 đến 10")]
    public double? Grade { get; set; }
}