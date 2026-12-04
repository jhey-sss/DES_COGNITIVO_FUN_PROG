using DES_COGNITIVO_FUN_PROG.Models;
using DES_COGNITIVO_FUN_PROG.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace DES_COGNITIVO_FUN_PROG.Controllers
{
    // plano grafico de mesas: muestra las mesas de un evento dibujadas en el salon y permite
    // moverlas, cambiar su color, agregarlas, editarlas y eliminarlas
    // el JavaScript (wwwroot/js/plano-mesas.js) llama a las acciones JSON de este controlador
    [Authorize(Roles = "Admin")]
    public class PlanoMesasController : Controller
    {
        private readonly GestionEventosContext _context;

        private static readonly Regex ColorHex = new Regex(@"^#[0-9a-fA-F]{6}$");
        private const int MaximoMesasPorEvento = 300;

        public PlanoMesasController(GestionEventosContext context)
        {
            _context = context;
        }

        // GET: PlanoMesas?idEvento=3
        // si no se indica evento se muestra el proximo evento (o el mas reciente si ya pasaron todos)
        public async Task<IActionResult> Index(int? idEvento)
        {
            var eventos = await _context.Eventos
                .Where(e => e.Activo)
                .OrderBy(e => e.Fecha)
                .ThenBy(e => e.Nombre)
                .ToListAsync();

            var model = new PlanoMesasViewModel
            {
                Eventos = eventos.Select(e => new PlanoEventoItem
                {
                    IdEvento = e.IdEvento,
                    Nombre = e.Nombre,
                    CodigoEvento = e.CodigoEvento,
                    Fecha = e.Fecha
                }).ToList()
            };

            if (eventos.Count == 0) return View(model);

            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var evento = eventos.FirstOrDefault(e => e.IdEvento == idEvento)
                         ?? eventos.FirstOrDefault(e => e.Fecha >= hoy)
                         ?? eventos.Last();

            model.IdEvento = evento.IdEvento;
            model.NombreEvento = evento.Nombre;
            model.CodigoEvento = evento.CodigoEvento;
            model.FechaEvento = evento.Fecha;
            model.LugarEvento = evento.Lugar;
            model.Mesas = await CargarMesasAsync(evento.IdEvento);

            return View(model);
        }

        // POST: PlanoMesas/Guardar
        // guarda la posicion, forma, giro y colores de todas las mesas del evento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guardar([FromBody] GuardarPlanoRequest request)
        {
            if (request == null || request.Mesas == null)
                return Error("Los datos del plano no son válidos.");

            if (!await _context.Eventos.AnyAsync(e => e.IdEvento == request.IdEvento && e.Activo))
                return Error("El evento no existe o está desactivado.");

            var mesas = await _context.Mesas
                .Include(m => m.PlanoMesa)
                .Where(m => m.IdEvento == request.IdEvento && m.Activo == true)
                .ToListAsync();

            foreach (var item in request.Mesas.GroupBy(i => i.IdMesa).Select(g => g.First()))
            {
                // una mesa que ya no existe (por ejemplo la eliminaron en otra pestaña) simplemente se ignora
                var mesa = mesas.FirstOrDefault(m => m.IdMesa == item.IdMesa);
                if (mesa == null) continue;

                var error = ValidarItem(item);
                if (error != null) return Error(error);

                var plano = mesa.PlanoMesa;
                if (plano == null)
                {
                    plano = new PlanoMesa { IdMesa = mesa.IdMesa };
                    mesa.PlanoMesa = plano;
                }

                plano.PosX = Math.Round(item.PosX, 2);
                plano.PosY = Math.Round(item.PosY, 2);
                plano.Forma = item.Forma!;
                plano.Rotacion = item.Forma == "rectangular" ? item.Rotacion : 0; // solo las rectangulares giran
                plano.ColorMantelNombre = item.MantelNombre!.Trim();
                plano.ColorMantelHex = item.MantelHex!.ToLower();
                plano.ColorServilletaNombre = item.ServilletaNombre!.Trim();
                plano.ColorServilletaHex = item.ServilletaHex!.ToLower();
                plano.FechaActualizacion = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // POST: PlanoMesas/CrearMesa
        // crea una mesa nueva en el evento (queda tambien disponible en Eventos, Invitados, etc.) ya ubicada en el plano
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearMesa([FromBody] CrearMesaPlanoRequest request)
        {
            if (request == null) return Error("Los datos de la mesa no son válidos.");
            if (request.Forma != "redonda" && request.Forma != "rectangular") return Error("La forma de la mesa no es válida.");
            if (request.PosX < 0 || request.PosX > 100 || request.PosY < 0 || request.PosY > 100) return Error("La posición de la mesa no es válida.");

            if (!await _context.Eventos.AnyAsync(e => e.IdEvento == request.IdEvento && e.Activo))
                return Error("El evento no existe o está desactivado.");

            var existentes = await _context.Mesas
                .Where(m => m.IdEvento == request.IdEvento && m.Activo == true)
                .ToListAsync();

            if (existentes.Count >= MaximoMesasPorEvento) return Error($"Un evento no puede tener más de {MaximoMesasPorEvento} mesas.");

            int numero = existentes.Count == 0 ? 1 : existentes.Max(m => m.NumeroMesa) + 1;
            if (numero > 999) return Error("El número de mesa máximo es 999.");

            // la capacidad de la mesa nueva se copia de la ultima mesa (8 si es la primera)
            int capacidad = existentes.OrderByDescending(m => m.NumeroMesa).Select(m => m.Capacidad).FirstOrDefault();
            if (capacidad < 1) capacidad = 8;

            var mesa = new Mesa
            {
                IdEvento = request.IdEvento,
                NumeroMesa = numero,
                Capacidad = capacidad,
                Activo = true,
                PlanoMesa = new PlanoMesa
                {
                    PosX = Math.Round(request.PosX, 2),
                    PosY = Math.Round(request.PosY, 2),
                    Forma = request.Forma!,
                    Rotacion = 0,
                    FechaActualizacion = DateTime.Now
                }
            };

            _context.Mesas.Add(mesa);
            await _context.SaveChangesAsync();

            return Json(new { ok = true, mesa = ConvertirMesa(mesa, new List<Invitado>()) });
        }

        // POST: PlanoMesas/ActualizarMesa
        // cambia el numero, nombre y capacidad de una mesa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarMesa([FromBody] ActualizarMesaPlanoRequest request)
        {
            if (request == null) return Error("Los datos de la mesa no son válidos.");

            var mesa = await _context.Mesas.FirstOrDefaultAsync(m => m.IdMesa == request.IdMesa && m.Activo == true);
            if (mesa == null) return Error("La mesa no existe o fue eliminada.");

            if (request.NumeroMesa < 1 || request.NumeroMesa > 999) return Error("El número de mesa debe estar entre 1 y 999.");
            if (request.Capacidad < 1 || request.Capacidad > 100) return Error("La capacidad debe estar entre 1 y 100 invitados.");

            var nombre = string.IsNullOrWhiteSpace(request.NombreMesa) ? null : request.NombreMesa.Trim();
            if (nombre != null && nombre.Length > 100) return Error("El nombre de la mesa no puede superar los 100 caracteres.");

            if (await _context.Mesas.AnyAsync(m => m.IdEvento == mesa.IdEvento && m.Activo == true
                                                   && m.IdMesa != mesa.IdMesa && m.NumeroMesa == request.NumeroMesa))
                return Error($"Ya existe otra mesa con el número {request.NumeroMesa} en este evento.");

            // la capacidad no puede ser menor que los lugares que ya ocupan los invitados sentados en la mesa
            var invitados = await _context.Invitados
                .Where(i => i.IdMesa == mesa.IdMesa && i.Activo)
                .ToListAsync();
            int ocupados = invitados.Sum(i => 1 + (i.NumAcompañantes ?? 0));
            if (request.Capacidad < ocupados)
                return Error($"La mesa tiene {ocupados} lugares ocupados, la capacidad no puede ser menor. Mueve invitados desde Editar evento primero.");

            mesa.NumeroMesa = request.NumeroMesa;
            mesa.Capacidad = request.Capacidad;
            mesa.NombreMesa = nombre;
            await _context.SaveChangesAsync();

            return Json(new
            {
                ok = true,
                mesa = new { idMesa = mesa.IdMesa, numeroMesa = mesa.NumeroMesa, nombreMesa = mesa.NombreMesa, capacidad = mesa.Capacidad, ocupados }
            });
        }

        // POST: PlanoMesas/EliminarMesa
        // borrado logico de la mesa: sus invitados quedan "sin mesa"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarMesa([FromBody] EliminarMesaPlanoRequest request)
        {
            if (request == null) return Error("Los datos de la mesa no son válidos.");

            var mesa = await _context.Mesas
                .Include(m => m.PlanoMesa)
                .FirstOrDefaultAsync(m => m.IdMesa == request.IdMesa && m.Activo == true);
            if (mesa == null) return Error("La mesa no existe o ya fue eliminada.");

            var invitados = await _context.Invitados.Where(i => i.IdMesa == mesa.IdMesa).ToListAsync();
            foreach (var invitado in invitados) invitado.IdMesa = null;

            mesa.Activo = false;
            if (mesa.PlanoMesa != null) _context.PlanoMesas.Remove(mesa.PlanoMesa);

            await _context.SaveChangesAsync();
            return Json(new { ok = true, invitadosLiberados = invitados.Count });
        }

        // ---------------- apoyo ----------------

        private BadRequestObjectResult Error(string mensaje)
        {
            return BadRequest(new { ok = false, mensaje });
        }

        // devuelve el mensaje de error de un item del plano, o null si es valido
        private static string? ValidarItem(PlanoMesaGuardarItem item)
        {
            if (item.Forma != "redonda" && item.Forma != "rectangular") return "La forma de la mesa no es válida.";
            if (item.PosX < 0 || item.PosX > 100 || item.PosY < 0 || item.PosY > 100) return "La posición de una mesa está fuera del salón.";
            if (item.Rotacion < 0 || item.Rotacion > 359) return "El giro de la mesa debe estar entre 0 y 359 grados.";
            if (item.MantelHex == null || !ColorHex.IsMatch(item.MantelHex)) return "El color del mantel no es válido.";
            if (item.ServilletaHex == null || !ColorHex.IsMatch(item.ServilletaHex)) return "El color de las servilletas no es válido.";
            if (string.IsNullOrWhiteSpace(item.MantelNombre) || item.MantelNombre.Trim().Length > 50) return "El nombre del color del mantel no es válido.";
            if (string.IsNullOrWhiteSpace(item.ServilletaNombre) || item.ServilletaNombre.Trim().Length > 50) return "El nombre del color de las servilletas no es válido.";
            return null;
        }

        // mesas activas del evento con su plano y los invitados sentados en cada una
        private async Task<List<PlanoMesaDto>> CargarMesasAsync(int idEvento)
        {
            var mesas = await _context.Mesas
                .Include(m => m.PlanoMesa)
                .Where(m => m.IdEvento == idEvento && m.Activo == true)
                .OrderBy(m => m.NumeroMesa)
                .ToListAsync();

            var invitados = await _context.Invitados
                .Where(i => i.IdEvento == idEvento && i.Activo && i.IdMesa != null)
                .OrderBy(i => i.Nombres)
                .ToListAsync();

            return mesas
                .Select(m => ConvertirMesa(m, invitados.Where(i => i.IdMesa == m.IdMesa).ToList()))
                .ToList();
        }

        private static PlanoMesaDto ConvertirMesa(Mesa mesa, List<Invitado> invitados)
        {
            var plano = mesa.PlanoMesa;
            var dto = new PlanoMesaDto
            {
                IdMesa = mesa.IdMesa,
                NumeroMesa = mesa.NumeroMesa,
                NombreMesa = mesa.NombreMesa,
                Capacidad = mesa.Capacidad,
                Ocupados = invitados.Sum(i => 1 + (i.NumAcompañantes ?? 0)),
                Invitados = invitados.Select(i => new PlanoInvitadoDto
                {
                    Nombres = i.Nombres,
                    Confirmado = i.Confirmado,
                    Acompanantes = i.NumAcompañantes ?? 0
                }).ToList()
            };

            // si la mesa aun no tiene plano se envian los valores por defecto y el JavaScript la ubica en un lugar libre
            if (plano != null)
            {
                dto.PosX = plano.PosX;
                dto.PosY = plano.PosY;
                dto.Forma = plano.Forma;
                dto.Rotacion = plano.Rotacion;
                dto.MantelNombre = plano.ColorMantelNombre;
                dto.MantelHex = plano.ColorMantelHex;
                dto.ServilletaNombre = plano.ColorServilletaNombre;
                dto.ServilletaHex = plano.ColorServilletaHex;
            }

            return dto;
        }
    }
}
