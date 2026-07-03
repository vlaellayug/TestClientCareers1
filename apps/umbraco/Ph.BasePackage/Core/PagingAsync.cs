using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;

namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Generic class for generating pagination information from a collection of async items
    /// </summary>
    /// <remarks>
    /// This is used in conjunction with the <see cref="TagHelpers.PaginationTagHelper"/>
    /// </remarks>
    public class PagingAsync<T> : IPaginateable
    {
        private int _currentPage = 1;
        private int _totalPages = 0;
        private bool explicitlySetTotalSize = false;

        private static readonly PagingAsync<T> _pagingEmpty = new(AsyncEnumerable.Empty<T>(), 12, 1, 0);

        /// <summary>
        /// Create a new instance of the paging class for a given page size starting at a given page
        /// </summary>
        /// <param name="items">The list of items to page</param>
        /// <param name="pageSize">The number of nodes per page required</param>
        /// <param name="currentPage">The current page number</param>
        /// <param name="totalSize">The total number of results returned</param>
        public PagingAsync(IAsyncEnumerable<T> items, int pageSize, int currentPage, long totalSize)
        {
            Initialise(items, ref pageSize, ref currentPage, ref totalSize);
        }

        /// <summary>
        /// Create a new instance of the paging class for a given page size, getting the current page from the querystring
        /// </summary>
        /// <param name="items">The list of items to page</param>
        /// <param name="pageSize">The number of nodes per page required</param>
        /// <param name="totalSize">The total number of results returned</param>
        /// <param name="queryString">The current querystring (which should have a value of the name in <paramref name="pageParam"/>)</param>
        public PagingAsync(IAsyncEnumerable<T> items, int pageSize, IQueryCollection queryString, long totalSize, string pageParam = "page")
        {
            if (queryString == null)
            {
                throw new ArgumentNullException(nameof(queryString), "The query string cannot be null when instantiating pagination.");
            }

            int currentPage = int.TryParse(queryString[pageParam], out currentPage) ? currentPage : 1;

            Initialise(items, ref pageSize, ref currentPage, ref totalSize);
        }

        /// <summary>
        /// Get all the Items
        /// </summary>
        public IAsyncEnumerable<T> Items { get; private set; } = AsyncEnumerable.Empty<T>();

        /// <summary>
        /// Gets whether there are any items to be paged
        /// </summary>
        public bool HasItems => this.Items != null;

        /// <summary>
        /// Get or set the page size (number of records per page)
        /// </summary>
        public int PageSize { get; set; } = 12;

        /// <summary>
        /// Get a count of how many items there are in total. This MUST be set.
        /// </summary>
        public long TotalItems { get; private set; }

        /// <summary>
        /// Get a count of how many pages of items there are for the current page size
        /// </summary>
        public int TotalPages
        {
            get
            {
                if (_totalPages == 0)
                {
                    _totalPages = (int)Math.Ceiling(this.TotalItems / (double)this.PageSize);
                }

                return _totalPages;
            }
        }

        /// <summary>
        /// Get or set the current page number
        /// </summary>
        public int CurrentPage
        {
            get => _currentPage;
            set
            {
                if (value < 1)
                {
                    value = 1;
                }
                else if (value > this.TotalPages)
                {
                    value = this.TotalPages;
                }

                _currentPage = value;
            }
        }


        /// <summary>
        /// Get a value indicating whether this is the first page of results
        /// </summary>
        public bool IsFirstPage => this.CurrentPage == 1;

        /// <summary>
        /// Get a value indicating whether this is the last page of results
        /// </summary>
        public bool IsLastPage => this.CurrentPage >= this.TotalPages;

        /// <summary>
        /// Gets a value indicating whether there is a previous page of results
        /// </summary>
        public bool HasPreviousPage => this.CurrentPage > 1;

        /// <summary>
        /// Gets a value indicating whether there is a next page of results
        /// </summary>
        public bool HasNextPage => this.CurrentPage < this.TotalPages;

        /// <summary>
        /// Get the index of where this set of results
        /// </summary>
        public int ResultStart => this.HasItems ? this.CurrentPage * this.PageSize - this.PageSize + 1 : 0;

        /// <summary>
        /// Gets the current page of items
        /// </summary>
        public virtual IAsyncEnumerable<T> CurrentItems
        {
            get
            {
                if (explicitlySetTotalSize)
                {
                    return this.HasItems ? this.Items : AsyncEnumerable.Empty<T>();
                }

                return this.HasItems ? this.Items.Skip((this.CurrentPage - 1) * this.PageSize).Take(this.PageSize) : AsyncEnumerable.Empty<T>();
            }
        }

        /// <summary>
        /// Gets a formatted string showing the pagination results eg. 1 to 4 of 21
        /// </summary>
        /// <returns>A formatted string </returns>
        public IHtmlContent GetResultFormattedString()
        {
            if (this.TotalItems <= 0)
            {
                return new HtmlString("<strong>0</strong> to <strong>0</strong> of <strong>0</strong> (no matches)");
            }

            return string.Format("<strong>{0}</strong> of <strong>{1}</strong>", this.CurrentPage, this.TotalItems).ToHtmlString();
        }

        /// <summary>
        /// Gets an empty pagingation reference
        /// </summary>
        /// <returns>An empty paging</returns>
        public static PagingAsync<T> Empty() => _pagingEmpty;

        private void Initialise(IAsyncEnumerable<T> items, ref int pageSize, ref int currentPage, ref long totalSize)
        {
            this.Items = items ?? AsyncEnumerable.Empty<T>();

            if (pageSize < 1)
            {
                pageSize = 3;
            }

            if (currentPage < 1)
            {
                currentPage = 1;
            }


            this.TotalItems = totalSize;
            explicitlySetTotalSize = true;

            // we only set currentPage after total size has been set (important!)

            this.PageSize = pageSize;
            this.CurrentPage = currentPage;
        }
    }
}