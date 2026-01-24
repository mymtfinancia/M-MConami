using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database.Partials;

namespace taurus_data.Models.Database
{
    public partial class TipoNegocio : IDbCatalogItem
    {
        bool? IDbCatalogItem.Estado { get => Estado; set => throw new NotImplementedException(); }
    }
}
