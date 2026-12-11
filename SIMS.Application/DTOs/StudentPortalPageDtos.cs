using SIMS.Domain.Common;

namespace SIMS.Application.DTOs;

// ===== Personal Profile =====
public class StudentProfileDto
{
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public string? AvatarPath { get; set; }
}

// ===== Course Registration =====
public class RegistrationFilter
{
    public string? Search { get; set; }     // Course code or title
    public string? Status { get; set; }     // "enrolled" = registered, "available" = not registered
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class RegistrationCourseDto
{
    public Guid CourseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string LecturerName { get; set; } = string.Empty;
    public string? PrerequisiteCode { get; set; }
    public bool IsEnrolled { get; set; }
    public bool HasGrade { get; set; }
}

public class RegistrationPageDto
{
    public string DepartmentName { get; set; } = string.Empty;
    public string? SemesterName { get; set; }
    public bool CanRegister { get; set; }
    public int RegisteredCourseCount { get; set; }
    public int RegisteredCredits { get; set; }
    public RegistrationFilter Filter { get; set; } = new();
    public PagedResult<RegistrationCourseDto> Courses { get; set; } = new();
}

// ===== Transcript =====
public class GradeRowDto
{
    public string SemesterName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string LecturerName { get; set; } = string.Empty;
    public double? Grade { get; set; }
}

public class StudentGradesDto
{
    public Guid? SemesterId { get; set; }

    // Calculated across all graded courses, independent of the semester filter
    public int PassedCredits { get; set; }
    public double? Cpa { get; set; }
    public int GradedCourseCount { get; set; }

    public List<GradeRowDto> Rows { get; set; } = new();
}