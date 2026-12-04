using Microsoft.EntityFrameworkCore;

namespace DES_COGNITIVO_FUN_PROG.Helpers
{
    // lista paginada reutilizable: hereda de List<T> para que las vistas puedan seguir recorriendola igual que antes
    public class PaginatedList<T> : List<T>
    {
        public const int TamanoPaginaPorDefecto = 10;

        public int PaginaActual { get; private set; }
        public int TotalPaginas { get; private set; }
        public int TotalRegistros { get; private set; }
        public int TamanoPagina { get; private set; }

        public bool TienePaginaAnterior => PaginaActual > 1;
        public bool TienePaginaSiguiente => PaginaActual < TotalPaginas;

        public PaginatedList(List<T> items, int totalRegistros, int paginaActual, int tamanoPagina)
        {
            TotalRegistros = totalRegistros;
            PaginaActual = paginaActual;
            TamanoPagina = tamanoPagina;
            TotalPaginas = (int)Math.Ceiling(totalRegistros / (double)tamanoPagina);
            AddRange(items);
        }

        // pagina directamente en la base de datos (Skip/Take), la consulta ya debe venir ordenada
        public static async Task<PaginatedList<T>> CrearAsync(IQueryable<T> consulta, int? pagina, int tamanoPagina = TamanoPaginaPorDefecto)
        {
            int total = await consulta.CountAsync();
            int totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)tamanoPagina));

            // si piden una pagina que no existe (menor a 1 o mayor al total) se corrige al rango valido
            int paginaActual = Math.Min(Math.Max(pagina ?? 1, 1), totalPaginas);

            var items = await consulta
                .Skip((paginaActual - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            return new PaginatedList<T>(items, total, paginaActual, tamanoPagina);
        }

        // pagina una lista que ya esta en memoria (se usa en la lista de invitados por evento)
        public static PaginatedList<T> Crear(List<T> origen, int? pagina, int tamanoPagina = TamanoPaginaPorDefecto)
        {
            int total = origen.Count;
            int totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)tamanoPagina));
            int paginaActual = Math.Min(Math.Max(pagina ?? 1, 1), totalPaginas);

            var items = origen
                .Skip((paginaActual - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return new PaginatedList<T>(items, total, paginaActual, tamanoPagina);
        }
    }
}
