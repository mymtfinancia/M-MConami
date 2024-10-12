using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Vendor
{
    public record DataTableAjaxRequest
    {
        public int IdEstado { get; set; } = 0;
        public int Draw { get; set; }
        public int Start { get; set; }
        public int Length { get; set; }
        public Dictionary<string, string> Search { get; set; }
        public Dictionary<string, string>[] Order { get; set; }
        public Dictionary<string, string>[] Columns { get; set; }

        public DataTableProcessedModel GetProcessed()
        {
            string search = Search["value"]?.Trim() ?? "";
            var column = Columns[Convert.ToInt32(Order[0]["column"])];
            string sortColumn = column["name"] ?? column["data"];
            bool sortDirection = Order[0]["dir"].ToLower() == "asc";

            return new DataTableProcessedModel(Draw, Start, Length, search, sortColumn, sortDirection);
        }

        public record DataTableProcessedModel(int Draw, int Start, int Length, string Search, string SortColumnName, bool SortAscending);
    }
}
