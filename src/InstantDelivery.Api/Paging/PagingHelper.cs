using System;
using System.ComponentModel;
using System.Linq;
using InstantDelivery.Domain.Extensions;
using InstantDelivery.Model.Paging;

namespace InstantDelivery.Api.Paging
{
    /// <summary>
    /// 照老的 Service/Paging/PagingHelper.cs：source 应该已经是 DTO 的查询（先映射再排序）。
    /// 排序、计数、分页都在数据库里做。SortProperty 为空（包括老客户端传的 SortProperty=）按 Id 排。
    /// </summary>
    public static class PagingHelper
    {
        public static PagedResult<T> GetPagedResult<T>(IQueryable<T> source, PageQuery query)
        {
            if (string.IsNullOrEmpty(query.SortProperty))
            {
                source = source.OrderByProperty("Id");
            }
            else if (query.SortDirection == ListSortDirection.Descending)
            {
                source = source.OrderByDescendingProperty(query.SortProperty);
            }
            else
            {
                source = source.OrderByProperty(query.SortProperty);
            }
            var pageCount = (int)Math.Ceiling(source.Count() / (double)query.PageSize);
            return new PagedResult<T>
            {
                PageCount = pageCount,
                PageCollection = source.Page(query.PageIndex, query.PageSize),
            };
        }
    }
}
