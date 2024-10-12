using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Records
{
    public record PaginationRequest(
        [Range(0, int.MaxValue)] int Start,
        [Range(1, int.MaxValue)] int Count
        )
    {
        public PaginationQuery? Filter { get; set; }
        public PaginationOrder? Order { get; set; }


        public record PaginationQuery(string Key, string? Query);
        public record PaginationOrder(string Key, bool Asc = true);
    }
}
