using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Core;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extension methods for PagingBase
    /// </summary>
    public static class PagingExtensions
    {
        #region IEnumerable

        /// <summary>
        /// Initialise paging for a list of items stored in a enumerable
        /// </summary>
        /// <param name="items">The items to paginate</param>
        /// <param name="pageSize">How many items per page to have</param>
        /// <param name="currentPage">The current page</param>
        public static Paging<T> ToPagedList<T>(this IEnumerable<T> items, int pageSize, int currentPage)
        {
            return new Paging<T>(items ?? [], pageSize, currentPage, totalSize: null);
        }

        public static Paging<T> ToPagedList<T>(this IEnumerable<T> items, int pageSize, int currentPage, long totalItems)
        {
            return new Paging<T>(items ?? [], pageSize, currentPage, totalSize: totalItems);
        }

        /// <summary>
        /// Creates an async list of <see cref="IAsyncEnumerable"/> items 
        /// </summary>
        /// <typeparam name="T">The type being paged</typeparam>
        /// <param name="items">The items to be paged</param>
        /// <param name="pageSize">How many items per page to have</param>
        /// <param name="currentPage">The current page</param>
        /// <param name="totalItems">How many items in the list</param>
        /// <returns></returns>
        public static PagingAsync<T> ToPagedListAsync<T>(this IAsyncEnumerable<T> items, int pageSize, int currentPage, long totalItems)
        {
            return new PagingAsync<T>(items ?? AsyncEnumerable.Empty<T>(), pageSize, currentPage, totalSize: totalItems);
        }

        /// <summary>
        /// Initialise paging for a list of items stored in a enumerable
        /// </summary>
        /// <param name="items">The items to paginate</param>
        /// <param name="pageSize">How many items per page to have</param>
        /// <param name="queryString">The current querystring (which should have a value called "page")</param>
        public static Paging<T> ToPagedList<T>(this IEnumerable<T> items, int pageSize, IQueryCollection queryString)
        {
            return new Paging<T>(items ?? [], pageSize, queryString, totalSize: null);
        }

        public static Paging<T> ToPagedList<T>(this IEnumerable<T> items, int pageSize, IQueryCollection queryString, int totalItems)
        {
            return new Paging<T>(items ?? [], pageSize, queryString, totalSize: totalItems);
        }

        public static PagingAsync<T> ToPagedListAsync<T>(this IAsyncEnumerable<T> items, int pageSize, IQueryCollection queryString, int totalItems)
        {
            return new PagingAsync<T>(items ?? AsyncEnumerable.Empty<T>(), pageSize, queryString, totalSize: totalItems);
        }

        #endregion IEnumerable

        #region IQueryable

        /// <summary>
        /// Initialise paging for a list of items stored in a IQueryable
        /// </summary>
        /// <param name="items">The items to paginate</param>
        /// <param name="pageSize">How many items per page to have</param>
        /// <param name="currentPage">The current page</param>
        public static Paging<T> ToPagedList<T>(this IQueryable<T> items, int pageSize, int currentPage)
        {
            return new Paging<T>(items ?? Enumerable.Empty<T>(), pageSize, currentPage);
        }

        /// <summary>
        /// Initialise paging for a list of items stored in a IQueryable
        /// </summary>
        /// <param name="items">The items to paginate</param>
        /// <param name="pageSize">How many items per page to have</param>
        /// <param name="queryString">The current querystring (which should have a value called "page")</param>
        public static Paging<T> ToPagedList<T>(this IQueryable<T> items, int pageSize, IQueryCollection queryString)
        {
            return new Paging<T>(items ?? Enumerable.Empty<T>(), pageSize, queryString);
        }

        #endregion IQueryable
    }
}