namespace SIMS.Application.DTOs;

public class CourseFilter
{
    public string? Search { get; set; }        // tìm theo mã hoặc tên môn
    public Guid? DepartmentId { get; set; }    // lọc theo khoa
    public Guid? FacultyId { get; set; }       // lọc theo giảng viên phụ trách
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}