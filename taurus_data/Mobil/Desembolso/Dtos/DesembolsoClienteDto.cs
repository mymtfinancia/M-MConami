using System;

namespace taurus_data.Mobil.Desembolso.Dtos
{
    public sealed class DesembolsoClienteDto
    {
        // Identificación / cliente
        public string CodigoCredito { get; init; } = string.Empty;
        public string Nombres { get; init; } = string.Empty;
        public string Apellidos { get; init; } = string.Empty;
        public string Celular { get; init; } = string.Empty;

        // Información útil para entrega/validación
        public string DireccionDomicilio { get; init; } = string.Empty;

        // Organización
        public int? IdSucursal { get; init; }
        public string Sucursal { get; init; } = string.Empty;

        // Responsables
        public int IdOficial { get; init; }
        public string OficialCredito { get; init; } = string.Empty;

        public int? IdPromotor { get; init; }
        public string Promotor { get; init; } = string.Empty;

        // Resumen del crédito
        public string TipoCredito { get; init; } = string.Empty;
        public decimal Capital { get; init; }
        public decimal MontoNc { get; init; }
        public decimal? MontoEntregar { get; init; }
        public decimal MontoCuota { get; init; }
        public int NumeroDeCuotas { get; init; }
        public decimal Plazo { get; init; }

        // Fechas
        public DateTime FechaDesembolso { get; init; }
        public DateTime FechaCancelacion { get; init; }

        // Auditoría básica (quién lo preparó/entregó)
        public string NombresDesembolsador { get; init; } = string.Empty;
        public string ApellidosDesembolsador { get; init; } = string.Empty;
        public string NombresElaborador { get; init; } = string.Empty;
        public string ApellidosElaborador { get; init; } = string.Empty;
    }
}