namespace SIMS.Application.DTOs;

// ===== Dùng chung =====
public class DashboardDepartmentStatDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int CourseCount { get; set; }
}

public class DashboardRecentEnrollmentDto
{
    public string StudentName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public double? Grade { get; set; }
}

// ===== Administrator =====
public class AdminDashboardDto
{
    public int TotalStudents { get; set; }
    public int TotalFaculties { get; set; }
    public int TotalDepartments { get; set; }
    public int TotalCourses { get; set; }
    public int UnassignedCourses { get; set; }
    public string? ActiveSemesterName { get; set; }
    public List<DashboardDepartmentStatDto> DepartmentStats { get; set; } = new();
    public List<DashboardRecentEnrollmentDto> RecentEnrollments { get; set; } = new();
}

// ===== Faculty (giảng viên) =====
public class DashboardTeachingClassDto
{
    public Guid CourseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int StudentCount { get; set; }
    public int UngradedCount { get; set; }
}

public class FacultyDashboardDto
{
    public string FullName { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? ActiveSemesterName { get; set; }
    public int CourseCount { get; set; }
    public int TotalStudents { get; set; }
    public int TotalUngraded { get; set; }
    public List<DashboardTeachingClassDto> Classes { get; set; } = new();
}

// ===== Student =====
public class DashboardCourseItemDto
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string LecturerName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public double? Grade { get; set; }
}

public class StudentDashboardDto
{
    public string FullName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? AvatarPath { get; set; }
    public string? ActiveSemesterName { get; set; }
    public int CurrentCourseCount { get; set; }
    public int CurrentCredits { get; set; }
    public int CompletedCourseCount { get; set; }
    public double? Gpa { get; set; }
    public double? Cpa { get; set; }
    public string? AcademicStatus { get; set; }
    public List<DashboardCourseItemDto> CurrentCourses { get; set; } = new();
}