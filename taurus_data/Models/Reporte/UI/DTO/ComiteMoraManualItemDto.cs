using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace taurus_data.Models.Reporte.UI.DTO
{
    public sealed class ComiteMoraManualItemDto
    {
        [JsonPropertyName("idCredito")]
        public int IdCredito { get; set; }

        [JsonPropertyName("idPromotor")]
        public int IdPromotor { get; set; }
    }
}
