using SIMS.Domain.Common;

namespace SIMS.Web.Models;

// Model dùng chung cho các trang danh sách có bộ lọc và phân trang
public class ListViewModel<TFilter, TItem> where TFilter : new()
{
    public TFilter Filter { get; set; } = new TFilter();
    public PagedResult<TItem> Result { get; set; } = new PagedResult<TItem>();
}