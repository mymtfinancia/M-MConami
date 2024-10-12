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
        public string Nombres { get; set; }

        [Required]
        public string Apellidos { get; set; }

        [Required]
        public string Cedula { get; set; }

        [Required]
        [EmailAddress]
        public string Correo { get; set; }

        [Required]
        public int Sucursal { get; set; }

        [Required]
        public int Puesto { get; set; }

        public int Estado { get; set; }

        public bool AccesoDomingoSi { get; set; }
        
        public bool GestionaCreditosSi { get; set; }
        
        public string NombreEnRecibo { get; set; } = string.Empty;
        
        public string Celular { get; set; } = string.Empty;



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
