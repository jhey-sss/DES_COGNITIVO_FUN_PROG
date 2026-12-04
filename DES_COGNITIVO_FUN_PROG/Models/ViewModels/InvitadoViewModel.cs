using System;
using DES_COGNITIVO_FUN_PROG.Helpers;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DES_COGNITIVO_FUN_PROG.Models.ViewModels
{

    // VIEWMODEL PARA EL ADMINISTRADOR (CRUD Completo)

    // est o es interno y no se puede acceder desde invitado
    public class InvitadoAdminViewModel
    {
        [Key]
        public int IdInvitado { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un evento.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un evento válido.")]
        [Display(Name = "Evento")]
        public int IdEvento { get; set; }

        // la mesa es opcional (tambien se puede importar un invitado sin mesa), si se elige una el controlador comprueba evento y cupo
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una mesa válida.")]
        [Display(Name = "Mesa Asignada")]
        public int? IdMesa { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "Los nombres son obligatorios.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Los nombres deben tener entre 3 y 100 caracteres.")]
        public string Nombres { get; set; } = null!;

        [Required(AllowEmptyStrings = false, ErrorMessage = "El DNI es obligatorio.")]
        [StringLength(20, MinimumLength = 8, ErrorMessage = "El documento debe tener entre 8 y 20 caracteres.")]
        [RegularExpression(@"^[0-9A-Za-z]+$", ErrorMessage = "Solo letras y números permitidos.")]
        public string DNI { get; set; } = null!;

        [StringLength(100, ErrorMessage = "El correo no puede exceder los 100 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        public string? Correo { get; set; }

        [StringLength(20, ErrorMessage = "El teléfono no puede exceder los 20 caracteres.")]
        [RegularExpression(@"^[\d\s\+\-]*$", ErrorMessage = "Formato de teléfono no válido.")]
        [DataType(DataType.PhoneNumber)]
        public string? Telefono { get; set; }

        [StringLength(255, ErrorMessage = "El texto no puede exceder los 255 caracteres.")]
        [Display(Name = "Restricciones Alimentarias")]
        public string? RestriccionesAlimentarias { get; set; }

        [Display(Name = "¿Asistencia Confirmada?")]
        public bool Confirmado { get; set; }

        [Required(ErrorMessage = "Especifique el número de acompañantes.")]
        [Range(0, 10, ErrorMessage = "El máximo permitido es 10 acompañantes.")]
        [Display(Name = "Acompañantes")]
        public int NumAcompañantes { get; set; } = 0;

        [DataType(DataType.Date)]
        public DateTime? FechaConfirmacion { get; set; }
    }


    // VIEWMODELS PARA EL INVITADO (Acceso y Confirmación)

    //plantiulla para el formularioo del cliente, esto si es visinle por el invitado, para realizar su registro
    public class BuscarInvitacionViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "El evento seleccionado no es válido.")]
        public int IdEvento { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "Por favor ingrese su número de documento (DNI).")]
        [StringLength(20, MinimumLength = 8, ErrorMessage = "El DNI debe contener entre 8 y 20 caracteres.")]
        [RegularExpression(@"^[0-9A-Za-z]+$", ErrorMessage = "El DNI solo puede contener letras y números, sin espacios ni caracteres especiales.")]
        [Display(Name = "Número de Documento")]
        public string DNI { get; set; } = null!;
    }

    public class InvitadoConfirmacionViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "El identificador del invitado no es válido.")]
        public int IdInvitado { get; set; }

        public string Nombres { get; set; } = null!; // Solo lectura en la vista

        [Display(Name = "¿Confirmas tu asistencia?")]
        public bool Confirmado { get; set; }

        [Required(ErrorMessage = "Especifique la cantidad de acompañantes.")]
        [Range(0, 10, ErrorMessage = "Solo se permiten de 0 a 10 acompañantes.")]
        [Display(Name = "Número de acompañantes")]
        public int NumAcompañantes { get; set; } = 0;

        [StringLength(255, ErrorMessage = "Por favor resuma sus restricciones en menos de 255 caracteres.")]
        [Display(Name = "Alergias o Restricciones Alimentarias")]
        public string? RestriccionesAlimentarias { get; set; }

        public List<string> CompañerosDeMesa { get; set; } = new List<string>();
    }

    // VIEWMODELS PARA LA LISTA DE INVITADOS CATEGORIZADA POR EVENTO

    // resumen de un evento para la pantalla principal de invitados (una tarjeta por evento)
    public class EventoInvitadosResumenViewModel
    {
        public int IdEvento { get; set; }
        public string CodigoEvento { get; set; } = null!;
        public string Nombre { get; set; } = null!;
        public DateOnly Fecha { get; set; }
        public string Lugar { get; set; } = null!;
        public string NombreEstado { get; set; } = null!;
        public string NombreCliente { get; set; } = null!;
        public int TotalInvitados { get; set; }
        public int TotalConfirmados { get; set; }
    }

    // datos de la pantalla que muestra unicamente los invitados de un evento
    public class InvitadosPorEventoViewModel
    {
        public int IdEvento { get; set; }
        public string CodigoEvento { get; set; } = null!;
        public string Nombre { get; set; } = null!;
        public DateOnly Fecha { get; set; }
        public string Lugar { get; set; } = null!;
        public string NombreEstado { get; set; } = null!;
        public string NombreCliente { get; set; } = null!;

        // contadores generales del evento (no cambian cuando se usa la barra de busqueda)
        public int TotalInvitados { get; set; }
        public int TotalConfirmados { get; set; }
        public int TotalPendientes { get; set; }
        public int PersonasConfirmadas { get; set; } // invitados confirmados + sus acompañantes

        public string? Busqueda { get; set; }
        public PaginatedList<Invitado> Invitados { get; set; } = new PaginatedList<Invitado>(new List<Invitado>(), 0, 1, PaginatedList<Invitado>.TamanoPaginaPorDefecto);
    }
}