namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Represents something can be paginated. Usually <see cref="Paging{T}"/>.
    /// </summary>
    public interface IPaginateable
    {
        int CurrentPage { get; set; }

        bool HasItems { get; }

        bool HasNextPage { get; }

        bool HasPreviousPage { get; }

        bool IsFirstPage { get; }

        bool IsLastPage { get; }

        int PageSize { get; set; }

        int ResultStart { get; }

        long TotalItems { get; }

        int TotalPages { get; }
    }
}