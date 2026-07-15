using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.PerfilEmpresa
{
    public  class PerfilDatosEmpresa
    {
        public decimal porcentageReprestamo { get; set; }

        public int porcentageMetaMora { get; set; }
        public int porcentageMetaMoraVencida { get; set; }
        public int porcentageMetaMoraDia { get; set; }
        public string nombreEmpresa {  get; set; } = string.Empty;
        public string slogan { get; set; } = string.Empty;
        public string celular { get; set; } = string.Empty;
        public bool sinRiesgo { get; set; }
        public string tipoEntidad { get; set; } = string.Empty;
        public string numCorrelativo { get; set; } = string.Empty;
        public string numEntidad { get; set; } = string.Empty;
        public bool smsHabilitado { get; set; }
        public bool smsnuevasol { get; set; }
        public bool smsconfirpago { get; set; }
        public string celnuevasol { get; set; } = string.Empty;
        public string tipocalcuota { get; set; } = string.Empty;
        public int frecrastreo { get; set; }
        public bool geolocal { get; set; }
        public decimal RecuperacionGestor100Clientes { get; set; }
        public decimal RecuperacionGestor130Clientes { get; set; }
        public decimal RecuperacionSupervisor { get; set; }
        public decimal MetaSucursal400Clientes { get; set; }
        public decimal MetaSucursal700Clientes { get; set; }
        public int porcentageMinimoNomina { get; set; } = 100;
        public bool porcentageActivo { get; set; }
        public bool mandarColillaInterna { get; set; }
        public bool restringirFechaSoliAdelanto { get; set; }
        public byte rangoAdelanto1DiaInicio { get; set; }
        public byte rangoAdelanto1DiaFin { get; set; }
        public byte rangoAdelanto2DiaInicio { get; set; }
        public byte rangoAdelanto2DiaFin { get; set; }
    }
}
