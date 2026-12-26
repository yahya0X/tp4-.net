namespace MovieRental.ViewModels
{
    public class PaginatedList<T> : List<T>
    {
        public int PageIndex { get; }
        public int TotalPages { get; }
        public bool HasPreviousPage => PageIndex > 1;
        public bool HasNextPage => PageIndex < TotalPages;

        public PaginatedList(List<T> items, int totalCount, int pageIndex, int pageSize) : base(items)
        {
            PageIndex = pageIndex;
            TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        }
    }
}
