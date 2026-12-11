using SIMS.Domain.Common;

namespace SIMS.Web.Models;

public class ListViewModel<TFilter, TItem> where TFilter : new()
{
    public TFilter Filter { get; set; } = new TFilter();
    public PagedResult<TItem> Result { get; set; } = new PagedResult<TItem>();
}