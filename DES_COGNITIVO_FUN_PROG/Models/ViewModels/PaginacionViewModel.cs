using DES_COGNITIVO_FUN_PROG.Helpers;

namespace DES_COGNITIVO_FUN_PROG.Models.ViewModels
{
    // datos que necesita la barra de paginacion (_Paginacion.cshtml) para dibujarse y armar los enlaces
    public class PaginacionViewModel
    {
        public int PaginaActual { get; set; }
        public int TotalPaginas { get; set; }
        public int TotalRegistros { get; set; }
        public int TamanoPagina { get; set; }

        // funcion que arma la url de una pagina conservando busqueda/filtros
        public Func<int, string?> Url { get; set; } = _ => "#";

        public static PaginacionViewModel De<T>(PaginatedList<T> lista, Func<int, string?> url) => new PaginacionViewModel
        {
            PaginaActual = lista.PaginaActual,
            TotalPaginas = lista.TotalPaginas,
            TotalRegistros = lista.TotalRegistros,
            TamanoPagina = lista.TamanoPagina,
            Url = url
        };
    }
}
