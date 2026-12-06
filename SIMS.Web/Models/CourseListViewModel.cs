using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Domain.Common;

namespace SIMS.Web.Models;

public class CourseListViewModel
{
    public CourseFilter Filter { get; set; } = new();
    public PagedResult<CourseDto> Result { get; set; } = new();
    public SelectList Departments { get; set; } = new SelectList(Enumerable.Empty<object>());
    public SelectList Faculties { get; set; } = new SelectList(Enumerable.Empty<object>());
}