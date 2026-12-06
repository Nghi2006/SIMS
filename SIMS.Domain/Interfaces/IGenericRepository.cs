using System.Linq.Expressions;
using SIMS.Domain.Common;

namespace SIMS.Domain.Interfaces;

public interface IGenericRepository<T> where T : class
{
    // ===== Các phương thức hiện có (giữ nguyên) =====
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression);
    Task AddAsync(T entity);
    Task AddRangeAsync(IEnumerable<T> entities);
    void Update(T entity);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);

    // ===== Mới: lấy kèm dữ liệu liên quan (ví dụ "AssignedFaculty.User", "Department") =====
    Task<T?> GetByIdAsync(Guid id, params string[] includes);
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression, params string[] includes);

    // ===== Mới: đếm, lọc, sắp xếp, phân trang (thực hiện trong database) =====
    Task<int> CountAsync(Expression<Func<T, bool>>? filter = null);
    Task<PagedResult<T>> GetPagedAsync(
        Expression<Func<T, bool>>? filter = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        int page = 1,
        int pageSize = 10,
        params string[] includes);
}