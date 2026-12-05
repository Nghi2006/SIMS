using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Common;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.Data;
using System.Linq.Expressions;

namespace SIMS.Persistence.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    // ===== Các phương thức hiện có (giữ nguyên) =====
    public async Task<T?> GetByIdAsync(Guid id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression)
    {
        return await _dbSet.Where(expression).ToListAsync();
    }

    public async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public async Task AddRangeAsync(IEnumerable<T> entities)
    {
        await _dbSet.AddRangeAsync(entities);
    }

    public void Update(T entity)
    {
        _dbSet.Update(entity);
    }

    public void Remove(T entity)
    {
        _dbSet.Remove(entity);
    }

    public void RemoveRange(IEnumerable<T> entities)
    {
        _dbSet.RemoveRange(entities);
    }

    // ===== Mới: lấy kèm dữ liệu liên quan =====
    private static IQueryable<T> ApplyIncludes(IQueryable<T> query, string[] includes)
    {
        foreach (var include in includes)
        {
            if (!string.IsNullOrWhiteSpace(include))
                query = query.Include(include);
        }
        return query;
    }

    public async Task<T?> GetByIdAsync(Guid id, params string[] includes)
    {
        // Mọi entity đều kế thừa BaseEntity nên có thuộc tính khóa "Id"
        return await ApplyIncludes(_dbSet, includes)
            .FirstOrDefaultAsync(e => EF.Property<Guid>(e, "Id") == id);
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression, params string[] includes)
    {
        return await ApplyIncludes(_dbSet.Where(expression), includes).ToListAsync();
    }

    // ===== Mới: đếm, lọc, sắp xếp, phân trang =====
    public async Task<int> CountAsync(Expression<Func<T, bool>>? filter = null)
    {
        return filter == null
            ? await _dbSet.CountAsync()
            : await _dbSet.CountAsync(filter);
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

        IQueryable<T> query = _dbSet;
        if (filter != null)
            query = query.Where(filter);

        // Đếm trước khi Include để câu lệnh đếm nhẹ hơn
        var totalCount = await query.CountAsync();

        query = ApplyIncludes(query, includes);

        // Phân trang cần thứ tự ổn định: nếu không có orderBy thì sắp theo Id
        query = orderBy != null
            ? orderBy(query)
            : query.OrderBy(e => EF.Property<Guid>(e, "Id"));

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
