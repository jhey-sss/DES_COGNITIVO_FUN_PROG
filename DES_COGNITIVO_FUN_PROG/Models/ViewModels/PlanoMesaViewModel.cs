namespace DES_COGNITIVO_FUN_PROG.Models.ViewModels
{
    // ---------- datos que se muestran en la vista del plano ----------

    public class PlanoMesasViewModel
    {
        // evento seleccionado (null si no hay eventos activos)
        public int? IdEvento { get; set; }
        public string? NombreEvento { get; set; }
        public string? CodigoEvento { get; set; }
        public DateOnly? FechaEvento { get; set; }
        public string? LugarEvento { get; set; }

        // todos los eventos activos para el selector
        public List<PlanoEventoItem> Eventos { get; set; } = new List<PlanoEventoItem>();

        // mesas del evento con su posicion y aspecto en el plano
        public List<PlanoMesaDto> Mesas { get; set; } = new List<PlanoMesaDto>();
    }

    public class PlanoEventoItem
    {
        public int IdEvento { get; set; }
        public string Nombre { get; set; } = null!;
        public string CodigoEvento { get; set; } = null!;
        public DateOnly Fecha { get; set; }
    }

    // una mesa del evento tal como la usa el JavaScript del plano
    public class PlanoMesaDto
    {
        public int IdMesa { get; set; }
        public int NumeroMesa { get; set; }
        public string? NombreMesa { get; set; }
        public int Capacidad { get; set; }
        public int Ocupados { get; set; }              // invitados + acompañantes sentados en la mesa
        public string Forma { get; set; } = "redonda"; // "redonda" o "rectangular"
        public decimal? PosX { get; set; }             // null = la mesa aun no tiene lugar en el plano
        public decimal? PosY { get; set; }
        public int Rotacion { get; set; }
        public string MantelNombre { get; set; } = "Blanco";
        public string MantelHex { get; set; } = "#ffffff";
        public string ServilletaNombre { get; set; } = "Dorado";
        public string ServilletaHex { get; set; } = "#d4a537";
        public List<PlanoInvitadoDto> Invitados { get; set; } = new List<PlanoInvitadoDto>();
    }

    public class PlanoInvitadoDto
    {
        public string Nombres { get; set; } = null!;
        public bool Confirmado { get; set; }
        public int Acompanantes { get; set; }
    }

    // ---------- peticiones que llegan desde el JavaScript (JSON) ----------

    public class GuardarPlanoRequest
    {
        public int IdEvento { get; set; }
        public List<PlanoMesaGuardarItem> Mesas { get; set; } = new List<PlanoMesaGuardarItem>();
    }

    public class PlanoMesaGuardarItem
    {
        public int IdMesa { get; set; }
        public decimal PosX { get; set; }
        public decimal PosY { get; set; }
        public string? Forma { get; set; }
        public int Rotacion { get; set; }
        public string? MantelNombre { get; set; }
        public string? MantelHex { get; set; }
        public string? ServilletaNombre { get; set; }
        public string? ServilletaHex { get; set; }
    }

    public class CrearMesaPlanoRequest
    {
        public int IdEvento { get; set; }
        public string? Forma { get; set; }
        public decimal PosX { get; set; }
        public decimal PosY { get; set; }
    }

    public class ActualizarMesaPlanoRequest
    {
        public int IdMesa { get; set; }
        public int NumeroMesa { get; set; }
        public string? NombreMesa { get; set; }
        public int Capacidad { get; set; }
    }

    public class EliminarMesaPlanoRequest
    {
        public int IdMesa { get; set; }
    }
}
