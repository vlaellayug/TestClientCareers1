using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;

namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Generic class for generating pagination information from a collection of items
    /// </summary>
    /// <remarks>
    /// This is used in conjunction with the <see cref="TagHelpers.PaginationTagHelper"/>
    /// </remarks>
    public class Paging<T> : IPaginateable
    {
        private int _currentPage = 1;
        private int _totalPages = 0;
        private long _totalItems = 0;
        private bool explicitlySetTotalSize = false;

        private static readonly Paging<T> _pagingEmpty = new([], 12, 1, 0);

        /// <summary>
        /// Create a new instance of the paging class for a given page size starting at a given page
        /// </summary>
        /// <param name="items">The list of items to page</param>
        /// <param name="pageSize">The number of nodes per page required</param>
        /// <param name="currentPage">The current page number</param>
        public Paging(IEnumerable<T> items, int pageSize, int currentPage, long? totalSize = null)
        {
            Initialise(items, ref pageSize, ref currentPage, ref totalSize);
        }

        /// <summary>
        /// Create a new instance of the paging class for a given page size, getting the current page from the querystring
        /// </summary>
        /// <param name="items">The list of items to page</param>
        /// <param name="pageSize">The number of nodes per page required</param>
        /// <param name="queryString">The current querystring (which should have a value of the name in <paramref name="pageParam"/>)</param>
        public Paging(IEnumerable<T> items, int pageSize, IQueryCollection queryString, string pageParam = "page", long? totalSize = null)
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
        public IEnumerable<T> Items { get; private set; } = [];

        /// <summary>
        /// Gets whether there are any items to be paged
        /// </summary>
        public bool HasItems => this.Items != null && this.Items.Any();

        /// <summary>
        /// Get or set the page size (number of records per page)
        /// </summary>
        public int PageSize { get; set; } = 12;

        /// <summary>
        /// Get a count of how many items there are in total
        /// </summary>
        public long TotalItems
        {
            get
            {
                if (_totalItems == 0)
                {
                    _totalItems = Items.Count();
                }

                return _totalItems;
            }
        }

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
        /// Get the index of where this set of results ends
        /// </summary>
        public int ResultEnd => this.HasItems ? this.ResultStart + this.CurrentItems.Count() - 1 : 0;

        /// <summary>
        /// Gets the current page of items
        /// </summary>
        public virtual IEnumerable<T> CurrentItems
        {
            get
            {
                if (explicitlySetTotalSize)
                {
                    return this.HasItems ? this.Items : [];
                }

                return this.HasItems ? this.Items.Skip((this.CurrentPage - 1) * this.PageSize).Take(this.PageSize) : [];
            }
        }

        /// <summary>
        /// Gets a formatted string showing the pagination results eg. 1 to 4 of 21
        /// </summary>
        /// <returns>A formatted string </returns>
        public IHtmlContent GetResultFormattedString(string to = "to", string of = "of", string noMatches = "no matches")
        {
            int start = this.ResultStart;
            int end = this.ResultEnd;

            if (this.TotalItems <= 0)
            {
                return new HtmlString($"<strong>0</strong> {to} <strong>0</strong> {of} <strong>0</strong> ({noMatches})");                
            }

            if (start != end)
            {
                return $"<strong>{start}</strong> {to} <strong>{end}</strong> {of} <strong>{TotalItems}</strong>".ToHtmlString();                
            }
            else
            {
                return $"<strong>{start}</strong> {of} <strong>{this.TotalItems}</strong>".ToHtmlString();                
            }
        }

        /// <summary>
        /// Gets an empty pagingation reference
        /// </summary>
        /// <returns>An empty paging</returns>
        public static Paging<T> Empty() => _pagingEmpty;

        private void Initialise(IEnumerable<T> items, ref int pageSize, ref int currentPage, ref long? totalSize)
        {
            this.Items = items ?? [];

            if (pageSize < 1)
            {
                pageSize = 3;
            }

            if (currentPage < 1)
            {
                currentPage = 1;
            }

            if (totalSize.HasValue && totalSize.Value > 0)
            {
                _totalItems = totalSize.Value;
                explicitlySetTotalSize = true;
            }

            // we only set currentPage after total size has been set (important!)

            this.PageSize = pageSize;
            this.CurrentPage = currentPage;
        }
    }
}