namespace SIMS.Application.DTOs;

public class CourseFilter
{
    public string? Search { get; set; }        // Search by course code or title
    public Guid? DepartmentId { get; set; }    // Filter by department
    public Guid? FacultyId { get; set; }       // Filter by assigned lecturer
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}