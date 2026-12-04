using System;
using System.Collections.Generic;

namespace DES_COGNITIVO_FUN_PROG.Models;

// ubicacion y aspecto de una mesa dentro del plano grafico del salon (relacion 1 a 1 con Mesa)
// el evento se obtiene a traves de la mesa: PlanoMesa -> Mesa -> Evento
public partial class PlanoMesa
{
    public int IdPlanoMesa { get; set; }

    public int IdMesa { get; set; }

    // posicion dentro del salon en porcentaje (0 a 100) para que el plano se adapte a cualquier tamaño de pantalla
    public decimal PosX { get; set; }

    public decimal PosY { get; set; }

    // "redonda" o "rectangular"
    public string Forma { get; set; } = "redonda";

    // giro en grados (0 a 359), solo se usa en las mesas rectangulares
    public int Rotacion { get; set; }

    public string ColorMantelNombre { get; set; } = "Blanco";

    public string ColorMantelHex { get; set; } = "#ffffff";

    public string ColorServilletaNombre { get; set; } = "Dorado";

    public string ColorServilletaHex { get; set; } = "#d4a537";

    public DateTime FechaActualizacion { get; set; }

    public virtual Mesa IdMesaNavigation { get; set; } = null!;
}
