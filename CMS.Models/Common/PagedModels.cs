// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Standard pagination request and paged result contracts across all CMS modules.

using System;
using System.Collections.Generic;

namespace CMS.Models.Common
{
    public class PagedRequest
    {
        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 25;

        public string? SearchTerm { get; set; }

        public string? SortBy { get; set; }

        public bool SortDescending { get; set; }

        public void Normalize(int maxPageSize = 200)
        {
            if (PageNumber < 1)
            {
                PageNumber = 1;
            }

            if (PageSize < 1)
            {
                PageSize = 25;
            }
            else if (PageSize > maxPageSize)
            {
                PageSize = maxPageSize;
            }
        }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new List<T>();

        public int TotalCount { get; set; }

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalPages => PageSize > 0
            ? (int)Math.Ceiling(TotalCount / (double)PageSize)
            : 0;

        public bool HasPreviousPage => PageNumber > 1;

        public bool HasNextPage => PageNumber < TotalPages;
    }
}
