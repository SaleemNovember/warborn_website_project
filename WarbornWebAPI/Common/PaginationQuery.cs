using WarbornWebAPI.Common.Exceptions;

namespace WarbornWebAPI.Common
{
    public sealed class PaginationQuery
    {
        public const int DefaultPage = 1;
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 100;

        private PaginationQuery()
        {
        }

        public int Page { get; private init; }
        public int PageSize { get; private init; }
        public string? Search { get; private init; }

        /// <summary>
        /// True when the caller explicitly asked for a page, so the endpoint returns
        /// the paged envelope instead of the legacy list payload.
        /// </summary>
        public bool IsPaged { get; private init; }

        public int Skip => (int)Math.Min((long)(Page - 1) * PageSize, int.MaxValue);

        public static PaginationQuery FromQuery(int? page, int? pageSize, string? search)
        {
            if (page is < 1)
                throw new BadRequestException("page must be at least 1.");

            if (pageSize is < 1)
                throw new BadRequestException("pageSize must be at least 1.");

            if (pageSize > MaxPageSize)
                throw new BadRequestException($"pageSize cannot exceed {MaxPageSize}.");

            return new PaginationQuery
            {
                Page = page ?? DefaultPage,
                PageSize = pageSize ?? DefaultPageSize,
                Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                IsPaged = page.HasValue || pageSize.HasValue
            };
        }
    }
}
