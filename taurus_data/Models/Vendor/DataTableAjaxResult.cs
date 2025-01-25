using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Vendor
{
    public class DataTableAjaxResult<T>
    {
        public int Draw { get; set; }
        public int RecordsFiltered { get; set; }
        public int RecordsTotal { get; set; }
        public decimal? TotalSum { get; set; }
        public decimal? TotalSum2 { get; set; }
        public List<T>? Data { get; set; }
    }
}
