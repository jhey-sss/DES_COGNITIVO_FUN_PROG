using System.ComponentModel.DataAnnotations;

namespace DES_COGNITIVO_FUN_PROG.Models.ViewModels
{
    public class MesaViewModel
    {
        [Key]
        public int IdMesa { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un evento.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un evento válido.")]
        [Display(Name = "Evento")]
        public int IdEvento { get; set; }

        [Required(ErrorMessage = "El número de mesa es obligatorio.")]
        [Range(1, 999, ErrorMessage = "El número de la mesa debe estar entre 1 y 999.")]
        [Display(Name = "Número de Mesa")]
        public int NumeroMesa { get; set; }

        [Required(ErrorMessage = "La capacidad es obligatoria.")]
        [Range(1, 100, ErrorMessage = "La capacidad debe ser entre 1 y 100 personas.")]
        [Display(Name = "Capacidad")]
        public int Capacidad { get; set; }

        // opcional: letras y numeros separados por un espacio o por , . & / ' -  (permite "Familia VIP" o "Amigos del novio - Lima")
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre de la mesa debe tener entre 2 y 100 caracteres.")]
        [RegularExpression(@"^[\p{L}\p{N}]+(?:(?: ?[,.&/'’-] ?| )[\p{L}\p{N}]+)*\.?$", ErrorMessage = "El nombre de la mesa contiene caracteres no permitidos o espacios innecesarios.")]
        [Display(Name = "Nombre de la Mesa (Opcional)")]
        public string? NombreMesa { get; set; }

        public bool? Activo { get; set; }
    }
}
