/* ==========================================================================
   Plano grafico de mesas
   Las mesas vienen de la base de datos (window.PLANO_CONFIG, lo arma Views/PlanoMesas/Index.cshtml)
   y los cambios se guardan llamando a PlanoMesasController:
     - Guardar        -> posicion, forma, giro y colores de todas las mesas (autoguardado)
     - CrearMesa      -> crea una mesa nueva del evento
     - ActualizarMesa -> numero, nombre y capacidad
     - EliminarMesa   -> borrado logico (los invitados quedan sin mesa)
   ========================================================================== */
(function () {
  "use strict";

  const CFG = window.PLANO_CONFIG;
  const venue = document.getElementById("venue");
  if (!CFG || !venue) return;

  const layer = document.getElementById("tables");
  const panel = document.getElementById("panel");
  const tokenInput = document.querySelector('#plano input[name="__RequestVerificationToken"]');

  /* ---------- Colores (nombre en español → hex) ---------- */
  const COLORS = [
    ["Blanco","#ffffff"],["Marfil","#fffff0"],["Crema","#f6ecd2"],["Beige","#e6d3b3"],["Champagne","#f2dfc0"],
    ["Dorado","#d4a537"],["Mostaza","#d9a920"],["Amarillo","#f5d63d"],["Durazno","#f9b99a"],["Naranja","#f28c28"],
    ["Terracota","#c8664a"],["Coral","#f26b5e"],["Rojo","#d12b2b"],["Vino","#722f37"],["Burdeos","#5d1a2a"],
    ["Rosa palo","#e8b4bc"],["Rosado","#f4a3c0"],["Fucsia","#d6247f"],["Lila","#c9a8e0"],["Lavanda","#b79ede"],
    ["Morado","#6a3d8f"],["Azul marino","#1d2a5c"],["Azul","#2f5fd0"],["Celeste","#8ecff0"],["Turquesa","#2bb7b3"],
    ["Menta","#a8e6cf"],["Verde","#2f9e5b"],["Verde oliva","#7a8444"],["Salvia","#9cb09a"],["Verde esmeralda","#0f7a5a"],
    ["Marrón","#6b4426"],["Gris","#9a9aa0"],["Plateado","#c4c7cc"],["Negro","#1c1c1f"]
  ];
  const norm = s => s.normalize("NFD").replace(/[\u0300-\u036f]/g,"").toLowerCase().trim();
  const esc = s => String(s == null ? "" : s).replace(/[&<>"']/g, c => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
  const round2 = n => Math.round(n * 100) / 100;

  /* ---------- Escala del salón y columnas ----------
     Medidas de la pista (en metros). Las columnas se recalculan solas para quedar a COL_DIST_M metros de cada esquina. */
  const PISTA_ANCHO_M = 6;
  const COL_DIST_M    = 2;
  const DANCE = {x:36, y:29, w:34, h:34};          // % del salón (igual que en el CSS)
  const mx = DANCE.w / PISTA_ANCHO_M;
  const my = mx * 0.75;
  const dd = COL_DIST_M / Math.SQRT2;
  const CORNERS = [[DANCE.x,DANCE.y,-1,-1],[DANCE.x+DANCE.w,DANCE.y,1,-1],[DANCE.x,DANCE.y+DANCE.h,-1,1],[DANCE.x+DANCE.w,DANCE.y+DANCE.h,1,1]];
  const COLS = CORNERS.map(([cx,cy,sx,sy]) => ({x:cx+sx*dd*mx, y:cy+sy*dd*my}));

  /* ---------- Estado: las mesas del evento ---------- */
  function fromServer(m){
    const rect = m.forma === "rectangular";
    return {
      id: m.idMesa, type: rect ? "rect" : "round",
      x: m.posX, y: m.posY, rot: rect ? (m.rotacion || 0) : 0,
      cloth:  {name: m.mantelNombre || "Blanco",     hex: m.mantelHex || "#ffffff"},
      napkin: {name: m.servilletaNombre || "Dorado", hex: m.servilletaHex || "#d4a537"},
      numero: m.numeroMesa, nombre: m.nombreMesa || "", capacidad: m.capacidad,
      ocupados: m.ocupados || 0, invitados: m.invitados || []
    };
  }
  function toServer(tb){
    return {
      idMesa: tb.id, posX: round2(tb.x), posY: round2(tb.y),
      forma: tb.type === "rect" ? "rectangular" : "redonda",
      rotacion: tb.type === "rect" ? (((tb.rot || 0) % 360) + 360) % 360 : 0,
      mantelNombre: tb.cloth.name, mantelHex: tb.cloth.hex,
      servilletaNombre: tb.napkin.name, servilletaHex: tb.napkin.hex
    };
  }

  let tables = (CFG.mesas || []).map(fromServer);
  let selected = null;

  /* ---------- Utilidades ---------- */
  function toHex(c){
    const d = document.createElement("span"); d.style.color = c; document.body.appendChild(d);
    const m = getComputedStyle(d).color.match(/\d+/g).map(Number); d.remove();
    return "#" + m.slice(0,3).map(v => v.toString(16).padStart(2,"0")).join("");
  }
  function lum(hex){
    const d = document.createElement("span"); d.style.color = hex; document.body.appendChild(d);
    const m = getComputedStyle(d).color.match(/\d+/g).map(Number); d.remove();
    return (0.299*m[0] + 0.587*m[1] + 0.114*m[2]) / 255;
  }
  const byId = id => tables.find(x => x.id == id);
  const $ = id => document.getElementById(id);

  /* ---------- Avisos y estado de guardado ---------- */
  let avisoTimer = null;
  function aviso(texto, tipo){
    const box = $("pm-aviso"); if (!box) return;
    box.className = "pm-aviso alert alert-" + (tipo || "info") + " py-2 small";
    box.textContent = texto;
    clearTimeout(avisoTimer);
    avisoTimer = setTimeout(() => { box.className = "pm-aviso d-none"; }, 6000);
  }
  function setEstado(t){ const e = $("pm-estado"); if (e) e.textContent = t; }

  /* ---------- Llamadas al servidor ---------- */
  async function post(url, body, keepalive){
    const headers = {"Content-Type": "application/json"};
    if (tokenInput) headers["RequestVerificationToken"] = tokenInput.value;
    let res;
    try {
      res = await fetch(url, {method:"POST", headers, body: JSON.stringify(body), credentials:"same-origin", keepalive: !!keepalive});
    } catch (e) { throw new Error("No se pudo conectar con el servidor."); }
    let data = null;
    try { data = await res.json(); } catch (e) {}
    if (!res.ok || !data || data.ok === false){
      throw new Error((data && data.mensaje) || "Ocurrió un error (¿la sesión expiró?). Recarga la página.");
    }
    return data;
  }

  /* ---------- Autoguardado de posicion, forma, giro y colores ---------- */
  let saveTimer = null, saving = false, dirty = false;
  function scheduleSave(){
    dirty = true; setEstado("Cambios sin guardar…");
    clearTimeout(saveTimer); saveTimer = setTimeout(() => guardarPlano(), 600);
  }
  async function guardarPlano(keepalive){
    if (saving || !dirty) return;
    saving = true; dirty = false; setEstado("Guardando…");
    let ok = false;
    try {
      await post(CFG.urls.guardar, {idEvento: CFG.idEvento, mesas: tables.map(toServer)}, keepalive);
      ok = true; setEstado("Plano guardado ✓");
    } catch (e) {
      dirty = true; setEstado("Error al guardar"); aviso(e.message, "danger");
    } finally {
      saving = false;
    }
    if (ok && dirty) scheduleSave();   // hubo cambios mientras se guardaba
  }
  window.addEventListener("pagehide", () => { if (dirty) guardarPlano(true); });

  /* ---------- Ubicar mesas ---------- */
  function freeSpot(others){
    const cands = []; for (let y = 22; y <= 90; y += 11) for (let x = 14; x <= 88; x += 12) cands.push([x,y]);
    const libres = cands.filter(([x,y]) => {
      if (x>34 && x<72 && y>26 && y<67) return false;      // pista
      if (x<14 && y>30 && y<62) return false;              // bar
      if (x>32 && x<70 && y>71 && y<86) return false;      // bocaditos
      if (COLS.some(c => Math.hypot(x-c.x,(y-c.y)*1.333) < 11)) return false; // columnas
      return true;
    });
    for (const d of [13,10,7]){
      const p = libres.find(([x,y]) => others.every(o => Math.hypot(o.x-x, o.y-y) > d));
      if (p) return p;
    }
    return [12 + (others.length * 9) % 76, 92];
  }

  // las mesas que todavia no tienen lugar en el plano se ubican solas y se guardan
  (function ubicarPendientes(){
    const pend = tables.filter(t => t.x == null || t.y == null);
    pend.forEach(tb => {
      const p = freeSpot(tables.filter(o => o !== tb && o.x != null));
      tb.x = p[0]; tb.y = p[1];
    });
    if (pend.length) setTimeout(scheduleSave, 0);
  })();

  /* ---------- Dibujar ---------- */
  function napkins(type){
    const pts = [];
    if (type === "round"){ for (let i = 0; i < 6; i++){ const a = i/6*Math.PI*2; pts.push([50+36*Math.cos(a), 50+36*Math.sin(a)]); } }
    else { [18,50,82].forEach(x => { pts.push([x,22]); pts.push([x,78]); }); }
    return pts.map(p => `<span class="nap" style="left:${p[0]}%;top:${p[1]}%"></span>`).join("");
  }
  function paint(el, tb){
    el.style.background = tb.cloth.hex;
    el.querySelectorAll(".nap").forEach(n => n.style.background = tb.napkin.hex);
    const color = lum(tb.cloth.hex) > .55 ? "#4a3a45" : "#fff";
    el.querySelector(".lbl").style.color = color;
    el.querySelector(".occ").style.color = color;
  }
  function applyRot(tb){
    const el = layer.querySelector(`[data-id="${tb.id}"]`); if (!el) return;
    const r = tb.type === "rect" ? (tb.rot || 0) : 0;
    el.style.transform = `translate(-50%,-50%) rotate(${r}deg)`;
    el.querySelector(".lbl").style.transform = `rotate(${-r}deg)`;
    el.querySelector(".occ").style.transform = `rotate(${-r}deg)`;
    const rg = $("rot-range"), rv = $("rot-val");
    if (rg && selected === tb.id){ rg.value = r; rv.textContent = r + "°"; }
  }
  function drawVenueFixed(){
    $("cols").innerHTML = COLS.map(c => `<div class="pm-pilar" style="left:${c.x}%;top:${c.y}%"></div>`).join("");
  }
  function render(){
    layer.innerHTML = "";
    tables.forEach(tb => {
      const el = document.createElement("div");
      el.className = "pm-mesa " + tb.type + (tb.id === selected ? " selected" : "") + (tb.ocupados > tb.capacidad ? " over" : "");
      el.dataset.id = tb.id;
      el.style.left = tb.x + "%"; el.style.top = tb.y + "%";
      el.title = "Mesa " + tb.numero + (tb.nombre ? " - " + tb.nombre : "") + " (" + tb.ocupados + "/" + tb.capacidad + ")";
      el.innerHTML = napkins(tb.type)
        + `<span class="lbl">${tb.type === "rect" ? "Mesa " : ""}${esc(tb.numero)}</span>`
        + `<span class="occ">${tb.ocupados}/${tb.capacidad}</span>`
        + (tb.type === "rect" ? `<span class="pm-rot" title="Arrastra para girar"></span>` : "");
      paint(el, tb);
      layer.appendChild(el);
      applyRot(tb);
    });
    $("count").textContent = tables.length + (tables.length === 1 ? " mesa" : " mesas");
    $("delTop").disabled = selected === null;
    renderPanel();
  }

  /* ---------- Arrastrar y girar ---------- */
  let drag = null, rotating = null;
  layer.addEventListener("pointerdown", e => {
    const handle = e.target.closest(".pm-rot");
    if (handle){
      const el = handle.closest(".pm-mesa");
      rotating = {el, tb: byId(el.dataset.id)};
      handle.setPointerCapture(e.pointerId);
      e.stopPropagation();
      return;
    }
    const el = e.target.closest(".pm-mesa"); if (!el) return;
    const tb = byId(el.dataset.id);
    const r = venue.getBoundingClientRect();
    drag = { el, tb, r, moved:false, sx:e.clientX, sy:e.clientY,
             ox: e.clientX - (r.left + tb.x/100*r.width), oy: e.clientY - (r.top + tb.y/100*r.height) };
    el.setPointerCapture(e.pointerId);
    el.classList.add("dragging");
  });
  layer.addEventListener("pointermove", e => {
    if (rotating){
      const b = rotating.el.getBoundingClientRect();
      let deg = Math.atan2(e.clientY-(b.top+b.height/2), e.clientX-(b.left+b.width/2))*180/Math.PI + 90;
      deg = ((Math.round(deg/5)*5) % 360 + 360) % 360;
      rotating.tb.rot = deg; applyRot(rotating.tb);
      return;
    }
    if (!drag) return;
    if (!drag.moved && Math.hypot(e.clientX-drag.sx, e.clientY-drag.sy) < 4) return;
    drag.moved = true;
    const {r, tb, el} = drag;
    const a = (tb.type === "rect" ? (tb.rot || 0) : 0)*Math.PI/180, w = el.offsetWidth, h = el.offsetHeight;
    const bw = Math.abs(w*Math.cos(a)) + Math.abs(h*Math.sin(a)), bh = Math.abs(w*Math.sin(a)) + Math.abs(h*Math.cos(a));
    const hw = bw/2/r.width*100, hh = bh/2/r.height*100;
    tb.x = Math.min(100-hw, Math.max(hw, (e.clientX-drag.ox-r.left)/r.width*100));
    tb.y = Math.min(100-hh, Math.max(hh, (e.clientY-drag.oy-r.top)/r.height*100));
    el.style.left = tb.x + "%"; el.style.top = tb.y + "%";
  });
  function endDrag(){
    if (rotating){ rotating = null; scheduleSave(); return; }
    if (!drag) return;
    const d = drag; drag = null;
    d.el.classList.remove("dragging");
    if (d.moved) scheduleSave();
    select(d.tb.id);
  }
  layer.addEventListener("pointerup", endDrag);
  layer.addEventListener("pointercancel", endDrag);
  venue.addEventListener("pointerdown", e => { if (!e.target.closest(".pm-mesa")) select(null); });

  function select(id){ selected = id; render(); }

  /* ---------- Agregar / eliminar mesas (se guardan en la base de datos) ---------- */
  let ocupado = false;
  async function add(type){
    if (ocupado) return; ocupado = true;
    try {
      const [x, y] = freeSpot(tables);
      const r = await post(CFG.urls.crear, {idEvento: CFG.idEvento, forma: type === "rect" ? "rectangular" : "redonda", posX: round2(x), posY: round2(y)});
      const tb = fromServer(r.mesa);
      tables.push(tb); select(tb.id);
      aviso("Mesa " + tb.numero + " creada. Ajusta su capacidad en el panel de la derecha.", "success");
    } catch (e) { aviso(e.message, "danger"); }
    finally { ocupado = false; }
  }
  async function remove(){
    const tb = byId(selected); if (!tb) return;
    const n = tb.invitados.length;
    const msg = n > 0
      ? `La mesa ${tb.numero} tiene ${n} invitado(s). Si la eliminas quedarán sin mesa. ¿Eliminar la mesa?`
      : `¿Eliminar la mesa ${tb.numero}?`;
    if (!confirm(msg)) return;
    try {
      await post(CFG.urls.eliminar, {idMesa: tb.id});
      tables = tables.filter(x => x !== tb); selected = null; render();
      aviso("Mesa " + tb.numero + " eliminada.", "success");
    } catch (e) { aviso(e.message, "danger"); }
  }
  $("addRound").onclick = () => add("round");
  $("addRect").onclick  = () => add("rect");
  $("delTop").onclick   = remove;
  $("reset").onclick    = () => {
    if (!confirm("¿Reorganizar todas las mesas automáticamente? Se perderán las posiciones actuales (los colores se conservan).")) return;
    const colocadas = [];
    tables.slice().sort((a, b) => a.numero - b.numero).forEach(tb => {
      const p = freeSpot(colocadas); tb.x = p[0]; tb.y = p[1]; tb.rot = 0; colocadas.push(tb);
    });
    selected = null; scheduleSave(); render();
  };
  document.addEventListener("keydown", e => {
    if (e.key === "Delete" && !/INPUT|TEXTAREA|SELECT/.test(document.activeElement.tagName)) { e.preventDefault(); remove(); }
  });

  /* ---------- Panel de la mesa seleccionada ---------- */
  function renderPanel(){
    const tb = byId(selected);
    if (!tb){
      panel.innerHTML = `<div class="pm-empty"><div class="big">🪑</div><h2>Elige una mesa</h2>
        <p class="hint">Toca cualquier mesa del plano para editar sus datos, ver sus invitados y cambiar el color del mantel y las servilletas.</p></div>`;
      return;
    }
    const lista = tb.invitados.length
      ? tb.invitados.map(i => `<li><span>${esc(i.nombres)}${i.acompanantes ? " (+" + i.acompanantes + ")" : ""}</span><span>${i.confirmado ? "✔" : "…"}</span></li>`).join("")
      : `<li class="vacio">Sin invitados asignados</li>`;

    panel.innerHTML = `
      <h2>Mesa ${esc(tb.numero)}</h2>
      <div class="pm-datos">
        <div><label for="f-num">N° de mesa</label><input type="number" id="f-num" min="1" max="999" value="${esc(tb.numero)}"></div>
        <div><label for="f-cap">Capacidad</label><input type="number" id="f-cap" min="1" max="100" value="${esc(tb.capacidad)}"></div>
        <div class="full"><label for="f-nom">Nombre (opcional)</label><input type="text" id="f-nom" maxlength="100" value="${esc(tb.nombre)}" placeholder="Ej. Familia, Amigos..."></div>
        <div class="full"><label for="f-forma">Forma</label>
          <select id="f-forma"><option value="round"${tb.type === "round" ? " selected" : ""}>Redonda</option><option value="rect"${tb.type === "rect" ? " selected" : ""}>Rectangular</option></select></div>
      </div>
      <div class="pm-ocup"><b>${tb.ocupados}</b> de <b>${tb.capacidad}</b> lugares ocupados${tb.ocupados > tb.capacidad ? ' <span class="text-danger">(excede la capacidad)</span>' : ""}</div>
      <ul class="pm-invitados">${lista}</ul>
      <p class="hint" style="margin:6px 0 0">Para cambiar invitados de mesa usa <b>Editar evento</b>.</p>

      ${section("cloth","Color del mantel",tb.cloth)}
      ${section("napkin","Color de servilletas",tb.napkin)}
      ${tb.type === "rect" ? `<label class="lbl-s">Giro de la mesa</label>
        <div class="rotrow"><button class="btn-ghost" id="rotL" title="Girar 90° a la izquierda">↺ 90°</button>
        <input type="range" id="rot-range" min="0" max="355" step="5" value="${tb.rot || 0}">
        <span id="rot-val">${tb.rot || 0}°</span>
        <button class="btn-ghost" id="rotR" title="Girar 90° a la derecha">↻ 90°</button></div>
        <p class="hint" style="margin:6px 0 0">También puedes arrastrar el punto rosado que sale arriba de la mesa.</p>` : ""}
      <div class="actions"><button class="btn-danger" id="delPanel"><i class="bi bi-trash"></i> Eliminar esta mesa</button></div>`;

    ["f-num","f-cap","f-nom"].forEach(id => $(id).addEventListener("change", () => actualizarDatos(tb)));
    $("f-forma").addEventListener("change", e => {
      tb.type = e.target.value; if (tb.type !== "rect") tb.rot = 0;
      scheduleSave(); render();
    });
    ["cloth","napkin"].forEach(k => wire(k, tb));
    $("delPanel").onclick = remove;
    if (tb.type === "rect"){
      const turn = d => { tb.rot = (((tb.rot || 0) + d) % 360 + 360) % 360; applyRot(tb); scheduleSave(); };
      $("rotL").onclick = () => turn(-90);
      $("rotR").onclick = () => turn(90);
      $("rot-range").addEventListener("input", e => { tb.rot = +e.target.value; applyRot(tb); });
      $("rot-range").addEventListener("change", scheduleSave);
    }
  }

  async function actualizarDatos(tb){
    const num = parseInt($("f-num").value, 10), cap = parseInt($("f-cap").value, 10), nom = $("f-nom").value.trim();
    let error = null;
    if (isNaN(num) || num < 1 || num > 999) error = "El número de mesa debe estar entre 1 y 999.";
    else if (isNaN(cap) || cap < 1 || cap > 100) error = "La capacidad debe estar entre 1 y 100 invitados.";
    else if (tables.some(o => o !== tb && o.numero === num)) error = "Ya existe otra mesa con el número " + num + " en este evento.";
    if (error){ aviso(error, "danger"); render(); return; }
    if (num === tb.numero && cap === tb.capacidad && nom === tb.nombre) return;
    try {
      const r = await post(CFG.urls.actualizar, {idMesa: tb.id, numeroMesa: num, nombreMesa: nom, capacidad: cap});
      tb.numero = r.mesa.numeroMesa; tb.nombre = r.mesa.nombreMesa || ""; tb.capacidad = r.mesa.capacidad; tb.ocupados = r.mesa.ocupados;
      aviso("Mesa actualizada.", "success");
    } catch (e) { aviso(e.message, "danger"); }
    render();
  }

  function section(k, title, c){
    return `<label class="lbl-s">${title}</label>
      <div class="current"><span class="chip" id="chip-${k}" style="background:${esc(c.hex)}"></span><b id="name-${k}">${esc(c.name)}</b></div>
      <input type="text" id="q-${k}" placeholder="Buscar color…" autocomplete="off">
      <div class="results" id="res-${k}"></div>
      <div class="custom-row"><span>o elige uno exacto:</span><input type="color" id="pick-${k}" value="${esc(c.hex)}"></div>`;
  }
  function wire(k, tb){
    const q = $("q-" + k), res = $("res-" + k);
    function list(){
      const s = norm(q.value);
      let items = COLORS.filter(c => norm(c[0]).includes(s)).map(c => ({name:c[0], hex:c[1]}));
      if (s && CSS.supports("color", q.value.trim()) && !items.some(i => norm(i.name) === s)){
        const v = q.value.trim(); items.unshift({name:v, hex:v});
      }
      res.innerHTML = items.length ? items.map((c, i) =>
        `<button class="sw ${c.hex.toLowerCase() === tb[k].hex.toLowerCase() ? "on" : ""}" data-i="${i}" title="${esc(c.name)}"><i style="background:${esc(c.hex)}"></i>${esc(c.name)}</button>`).join("")
        : `<div class="none">No encontré ese color. Prueba con el selector de abajo.</div>`;
      res.querySelectorAll(".sw").forEach(b => b.onclick = () => apply(items[b.dataset.i]));
      return items;
    }
    function apply(c){
      const hex = toHex(c.hex);                       // siempre se guarda como #rrggbb
      const nombre = c.name.charAt(0).toUpperCase() + c.name.slice(1);
      tb[k] = {name: nombre.slice(0, 50), hex};
      scheduleSave();
      $("chip-" + k).style.background = hex;
      $("name-" + k).textContent = tb[k].name;
      $("pick-" + k).value = hex;
      const el = layer.querySelector(`[data-id="${tb.id}"]`); if (el) paint(el, tb);
      list();
    }
    q.addEventListener("input", list);
    q.addEventListener("keydown", e => { if (e.key === "Enter"){ const it = list(); if (it[0]) apply(it[0]); } });
    $("pick-" + k).addEventListener("input", e => apply({name:"Personalizado " + e.target.value, hex:e.target.value}));
    list();
  }

  /* ---------- Exportar a imagen y PDF ---------- */
  function nombreArchivo(ext){
    return "Plano_" + (CFG.codigoEvento || "evento") + "_" + new Date().toISOString().slice(0,10) + "." + ext;
  }
  async function capturar(){
    if (typeof html2canvas === "undefined") throw new Error("No se cargó la librería html2canvas (revisa tu conexión a internet).");
    const previa = selected;
    if (previa !== null){ selected = null; render(); }   // sin el resaltado de la mesa seleccionada
    try {
      return await html2canvas(venue, {backgroundColor: null, scale: 2, useCORS: true});
    } finally {
      if (previa !== null){ selected = previa; render(); }
    }
  }
  async function exportarPNG(){
    try {
      setEstado("Generando imagen…");
      const canvas = await capturar();
      const a = document.createElement("a");
      a.href = canvas.toDataURL("image/png"); a.download = nombreArchivo("png");
      document.body.appendChild(a); a.click(); a.remove();
      setEstado("Imagen descargada ✓");
    } catch (e) { setEstado(""); aviso(e.message, "danger"); }
  }
  function rgb(hex){ const h = hex.replace("#",""); return [0,2,4].map(i => parseInt(h.substr(i,2),16)); }
  async function exportarPDF(){
    try {
      if (!window.jspdf) throw new Error("No se cargó la librería jsPDF (revisa tu conexión a internet).");
      setEstado("Generando PDF…");
      const canvas = await capturar();
      const doc = new window.jspdf.jsPDF({orientation:"portrait", unit:"mm", format:"a4"});
      const W = 210, margen = 15;

      // pagina 1: titulo y plano
      doc.setFontSize(18); doc.setFont("helvetica","bold"); doc.text("Plano de mesas", W/2, 16, {align:"center"});
      doc.setFontSize(11); doc.setFont("helvetica","normal");
      doc.text(String(CFG.nombreEvento || ""), W/2, 23, {align:"center"});
      doc.setFontSize(9); doc.setTextColor(110);
      doc.text([CFG.codigoEvento, CFG.fecha, CFG.lugar].filter(Boolean).join("  ·  "), W/2, 28, {align:"center"});
      doc.setTextColor(0);
      const altoImg = 215, anchoImg = altoImg * canvas.width / canvas.height;
      doc.addImage(canvas.toDataURL("image/png"), "PNG", (W-anchoImg)/2, 33, anchoImg, altoImg);

      // paginas siguientes: lista de mesas con sus invitados
      doc.addPage();
      let y = 18;
      doc.setFontSize(14); doc.setFont("helvetica","bold"); doc.text("Mesas e invitados", margen, y); y += 8;
      const ordenadas = tables.slice().sort((a, b) => a.numero - b.numero);
      ordenadas.forEach(tb => {
        const nombres = tb.invitados.map(i => i.nombres + (i.acompanantes ? " (+" + i.acompanantes + ")" : "")).join(", ");
        const lineas = nombres ? doc.splitTextToSize(nombres, W - 2*margen - 8) : ["Sin invitados asignados"];
        const alto = 6 + lineas.length * 4.5 + 3;
        if (y + alto > 285){ doc.addPage(); y = 18; }
        const c = rgb(toHex(tb.cloth.hex));
        doc.setFillColor(c[0], c[1], c[2]); doc.setDrawColor(150); doc.rect(margen, y - 3.5, 4, 4, "FD");
        doc.setFont("helvetica","bold"); doc.setFontSize(10);
        doc.text("Mesa " + tb.numero + (tb.nombre ? " - " + tb.nombre : "") + "   (" + tb.ocupados + "/" + tb.capacidad + ")", margen + 7, y);
        doc.setFont("helvetica","normal"); doc.setFontSize(9);
        doc.text(lineas, margen + 7, y + 5);
        y += alto;
      });
      doc.save(nombreArchivo("pdf"));
      setEstado("PDF descargado ✓");
    } catch (e) { setEstado(""); aviso(e.message, "danger"); }
  }
  $("exportPng").onclick = exportarPNG;
  $("exportPdf").onclick = exportarPDF;

  drawVenueFixed();
  render();
})();
