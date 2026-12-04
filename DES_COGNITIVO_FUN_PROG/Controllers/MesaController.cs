using DES_COGNITIVO_FUN_PROG.Helpers;
using DES_COGNITIVO_FUN_PROG.Models;
using DES_COGNITIVO_FUN_PROG.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DES_COGNITIVO_FUN_PROG.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MesaController : Controller
    {
        private readonly GestionEventosContext _context;

        // mismo limite que usan los formularios de evento y el plano de mesas
        private const int MaximoMesasPorEvento = 300;

        public MesaController(GestionEventosContext context)
        {
            _context = context;
        }

        // GET: Mesa
        // idEvento es opcional: si viene, solo se muestran las mesas de ese evento
        public async Task<IActionResult> Index(int? idEvento, int? pagina)
        {
            // Filtramos solo las mesas activas e incluimos la navegación del Evento para mostrar su nombre
            // tambien incluimos los invitados de cada mesa para mostrar cuantos lugares estan ocupados
            var consulta = _context.Mesas
                .Include(m => m.IdEventoNavigation)
                .Include(m => m.Invitados)
                .Where(m => m.Activo == true);

            // filtro opcional por evento
            if (idEvento != null)
            {
                consulta = consulta.Where(m => m.IdEvento == idEvento);
            }

            // orden descendente (la mesa mas reciente primero) y paginado de 10 en 10
            var mesasActivas = await PaginatedList<Mesa>.CrearAsync(consulta.OrderByDescending(m => m.IdMesa), pagina);

            // lista de eventos para el filtro de la vista
            var eventosFiltro = _context.Eventos.Where(e => e.Activo == true).ToList();
            ViewData["IdEvento"] = new SelectList(eventosFiltro, "IdEvento", "Nombre", idEvento);
            ViewData["IdEventoFiltro"] = idEvento;

            return View(mesasActivas);
        }

        // GET: Mesa/Create
        // si se llega desde la lista de mesas filtrada por un evento (Mesa/Create?idEvento=1) el evento ya viene seleccionado
        public IActionResult Create(int? idEvento)
        {
            // Cargamos los eventos activos para el DropDownList
            var eventosActivos = _context.Eventos.Where(e => e.Activo == true).ToList();
            ViewData["IdEvento"] = new SelectList(eventosActivos, "IdEvento", "Nombre", idEvento);

            var model = new MesaViewModel();
            if (idEvento != null) model.IdEvento = idEvento.Value;
            return View(model);
        }

        // POST: Mesa/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MesaViewModel model)
        {
            model.NombreMesa = string.IsNullOrWhiteSpace(model.NombreMesa) ? null : model.NombreMesa.Trim();

            // el numero de mesa no se puede repetir dentro del mismo evento, porque los invitados se asignan por mesa
            if (await _context.Mesas.AnyAsync(m => m.IdEvento == model.IdEvento && m.NumeroMesa == model.NumeroMesa && m.Activo == true))
            {
                ModelState.AddModelError("NumeroMesa", "Ya existe una mesa con este número en el evento seleccionado.");
            }

            // el evento tiene que existir, estar activo y no superar el maximo de mesas
            await ValidarEventoDeMesaAsync(model, null);

            if (ModelState.IsValid)
            {
                var mesa = new Mesa()
                {
                    IdEvento = model.IdEvento,
                    NumeroMesa = model.NumeroMesa,
                    Capacidad = model.Capacidad,
                    NombreMesa = model.NombreMesa,
                    Activo = true // Por defecto al crear
                };

                _context.Add(mesa);
                await _context.SaveChangesAsync();
                // volvemos a la lista de mesas del evento en el que se creo
                return RedirectToAction(nameof(Index), new { idEvento = model.IdEvento });
            }

            var eventosActivos = _context.Eventos.Where(e => e.Activo == true).ToList();
            ViewData["IdEvento"] = new SelectList(eventosActivos, "IdEvento", "Nombre", model.IdEvento);
            return View(model);
        }

        // GET: Mesa/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var mesa = await _context.Mesas.FindAsync(id);
            if (mesa == null || mesa.Activo == false) return NotFound();

            var model = new MesaViewModel()
            {
                IdMesa = mesa.IdMesa,
                IdEvento = mesa.IdEvento,
                NumeroMesa = mesa.NumeroMesa,
                Capacidad = mesa.Capacidad,
                NombreMesa = mesa.NombreMesa
            };

            var eventosActivos = _context.Eventos.Where(e => e.Activo == true).ToList();
            ViewData["IdEvento"] = new SelectList(eventosActivos, "IdEvento", "Nombre", model.IdEvento);

            return View(model);
        }

        // POST: Mesa/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MesaViewModel model)
        {
            if (id != model.IdMesa) return NotFound();

            model.NombreMesa = string.IsNullOrWhiteSpace(model.NombreMesa) ? null : model.NombreMesa.Trim();

            // el numero de mesa no se puede repetir dentro del mismo evento (ignoramos la propia mesa que estamos editando)
            if (await _context.Mesas.AnyAsync(m => m.IdEvento == model.IdEvento && m.NumeroMesa == model.NumeroMesa && m.Activo == true && m.IdMesa != model.IdMesa))
            {
                ModelState.AddModelError("NumeroMesa", "Ya existe una mesa con este número en el evento seleccionado.");
            }

            // si la mesa ya tiene invitados sentados no se puede cambiar de evento, porque los invitados quedarian en una mesa de otro evento
            var mesaActual = await _context.Mesas.AsNoTracking().FirstOrDefaultAsync(m => m.IdMesa == id);
            if (mesaActual != null && mesaActual.IdEvento != model.IdEvento
                && await _context.Invitados.AnyAsync(i => i.IdMesa == id && i.Activo == true))
            {
                ModelState.AddModelError("IdEvento", "No puedes cambiar el evento de una mesa que ya tiene invitados asignados.");
            }

            // el evento tiene que existir, estar activo y no superar el maximo de mesas
            await ValidarEventoDeMesaAsync(model, id);

            // la capacidad no puede ser menor que los lugares que ya ocupan los invitados (invitado + acompañantes)
            var sentados = await _context.Invitados.Where(i => i.IdMesa == id && i.Activo == true).ToListAsync();
            int ocupados = sentados.Sum(i => 1 + (i.NumAcompañantes ?? 0));
            if (model.Capacidad < ocupados)
            {
                ModelState.AddModelError("Capacidad", $"La mesa tiene {ocupados} lugares ocupados, la capacidad no puede ser menor.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var mesa = await _context.Mesas.FindAsync(id);
                    if (mesa == null) return NotFound();

                    mesa.IdEvento = model.IdEvento;
                    mesa.NumeroMesa = model.NumeroMesa;
                    mesa.Capacidad = model.Capacidad;
                    mesa.NombreMesa = model.NombreMesa;

                    _context.Update(mesa);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MesaExists(model.IdMesa)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            var eventosActivos = _context.Eventos.Where(e => e.Activo == true).ToList();
            ViewData["IdEvento"] = new SelectList(eventosActivos, "IdEvento", "Nombre", model.IdEvento);
            return View(model);
        }

        // GET: Mesa/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var mesa = await _context.Mesas
                .Include(m => m.IdEventoNavigation) // Incluimos el evento para mostrar el nombre en la vista
                .FirstOrDefaultAsync(m => m.IdMesa == id);

            if (mesa == null || mesa.Activo == false) return NotFound();

            var model = new MesaViewModel()
            {
                IdMesa = mesa.IdMesa,
                IdEvento = mesa.IdEvento,
                NumeroMesa = mesa.NumeroMesa,
                Capacidad = mesa.Capacidad,
                NombreMesa = mesa.NombreMesa
            };

            // Pasamos el nombre del evento a la vista mediante ViewBag para mostrarlo al eliminar
            ViewBag.NombreEvento = mesa.IdEventoNavigation.Nombre;
            ViewBag.InvitadosEnMesa = await _context.Invitados.CountAsync(i => i.IdMesa == mesa.IdMesa && i.Activo);

            return View(model);
        }

        // POST: Mesa/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, MesaViewModel model)
        {
            try
            {
                var mesa = await _context.Mesas.Include(m => m.PlanoMesa).FirstOrDefaultAsync(m => m.IdMesa == id);
                if (mesa == null || mesa.Activo == false) return NotFound();

                // Borrado lógico
                mesa.Activo = false;

                // la mesa ya no existe, tampoco su lugar en el plano
                if (mesa.PlanoMesa != null) _context.PlanoMesas.Remove(mesa.PlanoMesa);

                // los invitados que estaban sentados en esta mesa quedan sin mesa asignada
                var invitadosDeLaMesa = await _context.Invitados.Where(i => i.IdMesa == id).ToListAsync();
                foreach (var invitado in invitadosDeLaMesa)
                {
                    invitado.IdMesa = null;
                }

                _context.Mesas.Update(mesa);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MesaExists(model.IdMesa)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }

        private bool MesaExists(int id)
        {
            return _context.Mesas.Any(e => e.IdMesa == id);
        }

        // validaciones del evento elegido para la mesa (idMesaActual = null cuando se esta creando)
        private async Task ValidarEventoDeMesaAsync(MesaViewModel model, int? idMesaActual)
        {
            if (model.IdEvento < 1) return; // el error de "seleccione un evento" ya lo da el modelo

            if (!await _context.Eventos.AnyAsync(e => e.IdEvento == model.IdEvento && e.Activo == true))
            {
                ModelState.AddModelError("IdEvento", "El evento seleccionado no existe o está desactivado.");
                return;
            }

            var cantidad = await _context.Mesas.CountAsync(m => m.IdEvento == model.IdEvento && m.Activo == true && m.IdMesa != idMesaActual);
            if (cantidad >= MaximoMesasPorEvento)
            {
                ModelState.AddModelError("IdEvento", $"Un evento no puede tener más de {MaximoMesasPorEvento} mesas.");
            }
        }
    }
}