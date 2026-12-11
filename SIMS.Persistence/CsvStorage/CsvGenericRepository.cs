using System.Linq.Expressions;
using System.Reflection;
using SIMS.Domain.Common;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Persistence.CsvStorage;

public class CsvGenericRepository<T> : IGenericRepository<T> where T : class, new()
{
    private readonly CsvUnitOfWork _unitOfWork;

    public CsvGenericRepository(CsvUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Retrieve active records (automatically excludes soft-deleted records with IsDeleted = true)
    private async Task<List<T>> GetActiveItemsAsync()
    {
        var all = await _unitOfWork.GetTableAsync<T>();
        IEnumerable<T> query = all;

        if (typeof(BaseEntity).IsAssignableFrom(typeof(T)))
        {
            query = query.Where(e => !((BaseEntity)(object)e).IsDeleted);
        }

        // Preserve dependent query filter rules matching ApplicationDbContext:
        // Hide Enrollment / AcademicRecord if the related Student or Course has been soft-deleted
        if (typeof(T) == typeof(Enrollment))
        {
            var validStudentIds = (await _unitOfWork.GetTableAsync<Student>())
                .Where(s => !s.IsDeleted).Select(s => s.Id).ToHashSet();
            var validCourseIds = (await _unitOfWork.GetTableAsync<Course>())
                .Where(c => !c.IsDeleted).Select(c => c.Id).ToHashSet();

            query = query.Where(e =>
            {
                var enr = (Enrollment)(object)e;
                return validStudentIds.Contains(enr.StudentId) && validCourseIds.Contains(enr.CourseId);
            });
        }
        else if (typeof(T) == typeof(AcademicRecord))
        {
            var validStudentIds = (await _unitOfWork.GetTableAsync<Student>())
                .Where(s => !s.IsDeleted).Select(s => s.Id).ToHashSet();

            query = query.Where(e =>
            {
                var rec = (AcademicRecord)(object)e;
                return validStudentIds.Contains(rec.StudentId);
            });
        }

        return query.ToList();
    }

    private static Guid GetEntityId(object entity)
    {
        var prop = entity.GetType().GetProperty("Id");
        return prop?.GetValue(entity) is Guid id ? id : Guid.Empty;
    }

    // ===== Populate navigation properties via include paths (e.g., "AssignedFaculty.User") =====
    private async Task ApplyIncludesAsync(IEnumerable<T> items, string[] includes)
    {
        if (includes == null || includes.Length == 0) return;

        var list = items.ToList();
        if (list.Count == 0) return;

        foreach (var path in includes)
        {
            if (string.IsNullOrWhiteSpace(path)) continue;
            var segments = path.Split('.', StringSplitOptions.RemoveEmptyEntries);

            foreach (var item in list)
            {
                await PopulatePathAsync(item, segments, 0);
            }
        }
    }

    private async Task PopulatePathAsync(object currentObj, string[] segments, int index)
    {
        if (currentObj == null || index >= segments.Length) return;

        var navName = segments[index];
        var currentType = currentObj.GetType();
        var navProp = currentType.GetProperty(navName, BindingFlags.Public | BindingFlags.Instance);
        if (navProp == null) return;

        var relatedObj = navProp.GetValue(currentObj);
        if (relatedObj == null)
        {
            // Foreign key convention: Navigation "Department" -> "DepartmentId", "User" -> "UserId", etc.
            var fkProp = currentType.GetProperty(navName + "Id", BindingFlags.Public | BindingFlags.Instance);
            var fkValue = fkProp?.GetValue(currentObj);

            if (fkValue != null)
            {
                relatedObj = await _unitOfWork.FindEntityByKeyAsync(navProp.PropertyType, fkValue);
                navProp.SetValue(currentObj, relatedObj);
            }
        }

        if (relatedObj != null && index + 1 < segments.Length)
        {
            await PopulatePathAsync(relatedObj, segments, index + 1);
        }
    }

    // ===== Query Methods =====
    public async Task<T?> GetByIdAsync(Guid id)
    {
        var items = await GetActiveItemsAsync();
        return items.FirstOrDefault(e => GetEntityId(e) == id);
    }

    public async Task<T?> GetByIdAsync(Guid id, params string[] includes)
    {
        var entity = await GetByIdAsync(id);
        if (entity != null)
            await ApplyIncludesAsync(new[] { entity }, includes);
        return entity;
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await GetActiveItemsAsync();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression)
    {
        var items = await GetActiveItemsAsync();
        return items.AsQueryable().Where(expression).ToList();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression, params string[] includes)
    {
        var items = await GetActiveItemsAsync();
        // Pre-populate navigation properties in case the filter expression accesses related entities (e.g., s.User.Email)
        await ApplyIncludesAsync(items, includes);
        return items.AsQueryable().Where(expression).ToList();
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>>? filter = null)
    {
        var items = await GetActiveItemsAsync();
        return filter == null
            ? items.Count
            : items.AsQueryable().Count(filter);
    }

    public async Task<PagedResult<T>> GetPagedAsync(
        Expression<Func<T, bool>>? filter = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        int page = 1,
        int pageSize = 10,
        params string[] includes)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await GetActiveItemsAsync();
        await ApplyIncludesAsync(items, includes);

        IQueryable<T> query = items.AsQueryable();
        if (filter != null)
            query = query.Where(filter);

        var totalCount = query.Count();

        query = orderBy != null
            ? orderBy(query)
            : query.OrderBy(e => GetEntityId(e));

        var pagedItems = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<T>
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    // ===== Create / Update / Delete Methods (marks the table dirty so CompleteAsync writes to file) =====
    public async Task AddAsync(T entity)
    {
        var table = await _unitOfWork.GetTableAsync<T>();
        table.Add(entity);
        _unitOfWork.MarkDirty<T>();
    }

    public async Task AddRangeAsync(IEnumerable<T> entities)
    {
        var table = await _unitOfWork.GetTableAsync<T>();
        table.AddRange(entities);
        _unitOfWork.MarkDirty<T>();
    }

    public void Update(T entity)
    {
        // The entity already resides in the UnitOfWork in-memory list; simply mark dirty to persist to CSV
        _unitOfWork.MarkDirty<T>();
    }

    public void Remove(T entity)
    {
        var table = _unitOfWork.GetCachedTable<T>();
        if (table != null)
        {
            var id = GetEntityId(entity);
            table.RemoveAll(e => ReferenceEquals(e, entity) || (id != Guid.Empty && GetEntityId(e) == id));
            _unitOfWork.MarkDirty<T>();
        }
    }

    public void RemoveRange(IEnumerable<T> entities)
    {
        foreach (var entity in entities.ToList())
        {
            Remove(entity);
        }
    }
}