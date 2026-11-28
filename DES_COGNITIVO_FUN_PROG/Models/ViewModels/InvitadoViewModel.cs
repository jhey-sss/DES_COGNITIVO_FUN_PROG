using System;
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

        // la mesa es opcional: el formulario tiene la opcion "Sin mesa asignada" y el excel tambien permite invitados sin mesa
        // si se elige una mesa, el controlador comprueba que pertenezca al evento
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una mesa válida.")]
        [Display(Name = "Mesa Asignada")]
        public int? IdMesa { get; set; }

        // letras (con tildes y ñ) separadas por un espacio, un guion o un apostrofe
        [Required(AllowEmptyStrings = false, ErrorMessage = "Los nombres son obligatorios.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Los nombres deben tener entre 3 y 50 caracteres.")]
        [RegularExpression(@"^\p{L}+(?:[ '’-]\p{L}+)*$", ErrorMessage = "Los nombres solo pueden contener letras y un espacio entre palabras. No se permiten números, caracteres especiales ni espacios innecesarios.")]
        public string Nombres { get; set; } = null!;

        [Required(AllowEmptyStrings = false, ErrorMessage = "El DNI es obligatorio.")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "El documento debe tener entre 8 dígitos.")]
        [RegularExpression(@"^[0-9]{8}$", ErrorMessage = "El DNI solo puede contener números, sin letras, espacios ni caracteres especiales.")]
        [Display(Name = "DNI")]
        public string DNI { get; set; } = null!;

        [Required(AllowEmptyStrings = false, ErrorMessage = "El correo electrónico es obligatorio.")]
        [StringLength(100, ErrorMessage = "El correo no puede exceder los 100 caracteres.")]
        [EmailAddress(ErrorMessage = "Ingrese un formato de correo electrónico válido.")]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9-]{5,}(\.[a-zA-Z0-9-]+)*\.[a-zA-Z]{2,}$", ErrorMessage = "Ingrese un correo válido. El dominio debe tener como mínimo 5 caracteres y una extensión válida, sin espacios ni caracteres especiales no permitidos.")]

        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = null!;

        [Required(AllowEmptyStrings = false, ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(9, MinimumLength = 9, ErrorMessage = "El teléfono debe contener exactamente 9 dígitos.")]
        [RegularExpression(@"^[0-9]{9}$", ErrorMessage = "El teléfono debe contener exactamente 9 números, sin letras, espacios ni caracteres especiales.")]
        [DataType(DataType.PhoneNumber)]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = null!;

        // letras y numeros separados por un espacio o por , . ( ) ; : / ¿ ? ¡ ! -   (permite "Sin gluten, vegano" o "Alergia a mariscos (leve).")
        [Required(AllowEmptyStrings = false, ErrorMessage = "Debe especificar las restricciones alimentarias. Si no posee restricciones, escriba 'Ninguna'.")]
        [StringLength(255, MinimumLength = 3, ErrorMessage = "Las restricciones alimentarias deben contener entre 3 y 255 caracteres.")]
        [RegularExpression(@"^[\p{L}\p{N}]+(?:(?: ?[,.();:/¿?¡!-] ?| )[\p{L}\p{N}]+)*[.!?)]{0,2}$", ErrorMessage = "Las restricciones contienen caracteres no permitidos o espacios innecesarios.")]
        [Display(Name = "Restricciones Alimentarias")]
        public string RestriccionesAlimentarias { get; set; } = null!;

        [Display(Name = "¿Asistencia Confirmada?")]
        public bool Confirmado { get; set; }

        [Required(ErrorMessage = "Especifique el número de acompañantes.")]
        [Range(0, 10, ErrorMessage = "Solo se permiten entre 0 y 10 acompañantes.")]
        [Display(Name = "Acompañantes")]
        public int NumAcompañantes { get; set; } = 0;

        // la fecha la pone el controlador al confirmar, el formulario no la envia, por eso no es obligatoria
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Confirmación")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? FechaConfirmacion { get; set; }
    }


    // VIEWMODELS PARA EL INVITADO (Acceso y Confirmación)

    //plantiulla para el formularioo del cliente, esto si es visinle por el invitado, para realizar su registro
    public class BuscarInvitacionViewModel
    {
        [Required(ErrorMessage = "Debe especificar un evento.")]
        [Range(1, int.MaxValue, ErrorMessage = "El evento seleccionado no es válido.")]
        public int IdEvento { get; set; }

        [Required(AllowEmptyStrings = false, ErrorMessage = "Por favor ingrese su número de documento (DNI).")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "El DNI debe contener 8 dígitos.")]
        [RegularExpression(@"^[0-9]{8}$", ErrorMessage = "El DNI solo puede contener números, sin letras, espacios ni caracteres especiales.")]
        [Display(Name = "Número de Documento")]
        public string DNI { get; set; } = null!;
    }

    public class InvitadoConfirmacionViewModel
    {
        [Required(ErrorMessage = "El identificador del invitado es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El identificador del invitado no es válido.")]
        public int IdInvitado { get; set; }

        // solo para mostrar en la vista, el formulario no lo envia y el invitado no puede cambiarlo, por eso no se valida
        public string Nombres { get; set; } = null!; // Solo lectura en la vista

        [Display(Name = "¿Confirmas tu asistencia?")]
        public bool Confirmado { get; set; }

        [Required(ErrorMessage = "Especifique la cantidad de acompañantes.")]
        [Range(0, 10, ErrorMessage = "Solo se permiten de 0 a 10 acompañantes.")]
        [Display(Name = "Número de acompañantes")]
        public int NumAcompañantes { get; set; } = 0;

        [Required(AllowEmptyStrings = false, ErrorMessage = "Debe especificar sus alergias o restricciones. Si no tiene ninguna, escriba 'Ninguna'.")]
        [StringLength(255, MinimumLength = 3, ErrorMessage = "Las restricciones deben contener entre 3 y 255 caracteres.")]
        [RegularExpression(@"^[\p{L}\p{N}]+(?:(?: ?[,.();:/¿?¡!-] ?| )[\p{L}\p{N}]+)*[.!?)]{0,2}$", ErrorMessage = "Las restricciones contienen caracteres no permitidos o espacios innecesarios.")]
        [Display(Name = "Alergias o Restricciones Alimentarias")]
        public string RestriccionesAlimentarias { get; set; } = null!;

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
        public List<Invitado> Invitados { get; set; } = new List<Invitado>();
    }
}