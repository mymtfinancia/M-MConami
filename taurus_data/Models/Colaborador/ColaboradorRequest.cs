using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace taurus_data.Models.Colaborador
{

    public record ColaboradorRequest
    {
        public int Id { get; set; }

        [Required]
        public string Nombres { get; set; } = string.Empty;

        [Required]
        public string Apellidos { get; set; } = string.Empty;

        [Required]
        public string Cedula { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Correo { get; set; } = string.Empty;

        [Required]
        public int Sucursal { get; set; }

        [Required]
        public int Puesto { get; set; }

        public int Estado { get; set; }

        public bool AccesoDomingoSi { get; set; }
        
        public bool GestionaCreditosSi { get; set; }
        
        public string NombreEnRecibo { get; set; } = string.Empty;
        
        public string Celular { get; set; } = string.Empty;

        public bool AplicaDispensaSi { get; set; }

        public bool EsResponsableRecuperacion { get; set; }

    }

    public record CrearColaboradorRequest : ColaboradorRequest
    {
        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NuevaContraseña { get; set; }

        [DataType(DataType.Password)]
        [Compare("NuevaContraseña", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmarContraseña { get; set; }
    }

    public record ContraseñaColaboradorRequest
    {
        [Required]
        public int Id { get; set; }

        [StringLength(100)]
        [DataType(DataType.Password)]
        public string Contraseña { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string NuevaContraseña { get; set; }

        [DataType(DataType.Password)]
        [Compare("NuevaContraseña", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmarContraseña { get; set; }
    }
}
