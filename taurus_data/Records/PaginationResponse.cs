using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Records
{
    public record PaginationResponse<T>(int Start, int Total, IEnumerable<T> Records);
}
