import { api, exigirSesion, cerrarSesion } from './api.js';
import {
  pesos, porcentaje, fecha, fechaHora, hoyIso, mesActualIso, leerMes,
  etiquetaEstado, mostrarMensaje, ocultarMensaje, filasRangos
} from './utilidades.js';

const $ = id => document.getElementById(id);
const inputMes = $('mes');
const formVenta = $('form-venta');
const mensajeVenta = $('mensaje-venta');
const mensajeGeneral = $('mensaje-general');

let mesAbierto = true;

async function iniciar() {
  const usuario = await exigirSesion('Vendedor');
  if (!usuario) return;

  $('nombre-usuario').textContent = usuario.nombre;
  $('btn-salir').addEventListener('click', cerrarSesion);

  inputMes.value = mesActualIso();
  inputMes.max = mesActualIso();
  inputMes.addEventListener('change', cargar);

  formVenta.fecha.value = hoyIso();
  formVenta.fecha.max = hoyIso();
  formVenta.addEventListener('submit', registrarVenta);
  $('tabla-ventas').addEventListener('click', eliminarVenta);

  api('/api/rangos').then(r => { $('tabla-rangos').innerHTML = filasRangos(r); });
  await cargar();
}

async function cargar() {
  if (!inputMes.value) return;
  ocultarMensaje(mensajeGeneral);
  const { anio, mes } = leerMes(inputMes.value);

  try {
    const [devengado, ventas] = await Promise.all([
      api(`/api/devengado?anio=${anio}&mes=${mes}`),
      api(`/api/ventas?anio=${anio}&mes=${mes}`)
    ]);
    mostrarDevengado(devengado);
    mostrarVentas(ventas);
  } catch (error) {
    mostrarMensaje(mensajeGeneral, error.message);
  }
}

function mostrarDevengado(d) {
  mesAbierto = d.estado === 'ABIERTO';
  $('estado').innerHTML = etiquetaEstado(d.estado);
  $('t-ventas').textContent = pesos(d.totalVentasMes);
  $('t-devengado').textContent = pesos(d.totalMes.total);

  const [q1, q2] = d.quincenas;
  $('th-q1').textContent = `1ª quincena (${fecha(q1.desde).slice(0, 5)} – ${fecha(q1.hasta).slice(0, 5)})`;
  $('th-q2').textContent = `2ª quincena (${fecha(q2.desde).slice(0, 5)} – ${fecha(q2.hasta).slice(0, 5)})`;

  // Tarjeta de la quincena en curso (o la última del mes si se consulta un mes pasado)
  const q = d.quincenas.find(x => x.quincena === d.quincenaActual) ?? q2;
  $('t-quincena-titulo').textContent = d.quincenaActual ? `Quincena actual (${q.quincena}ª)` : `${q.quincena}ª quincena`;
  $('t-quincena').textContent = q.totalVentas > 0
    ? `${pesos(q.devengado.total)} · ${porcentaje(q.porcentaje)}`
    : pesos(0);
  $('t-siguiente').textContent = d.siguienteRango
    ? `Te faltan ${pesos(d.siguienteRango.faltante)} en ventas para subir al ${porcentaje(d.siguienteRango.porcentaje)}.`
    : (d.quincenaActual && mesAbierto ? 'Estás en el porcentaje máximo.' : '');

  const fila = (concepto, f, destacado = false) => `
    <tr${destacado ? ' class="destacado"' : ''}>
      <td>${concepto}</td>
      <td class="num">${f(q1)}</td>
      <td class="num">${f(q2)}</td>
      <td class="num">${f(null)}</td>
    </tr>`;

  $('tabla-detalle').innerHTML = [
    fila('Ventas', x => pesos(x ? x.totalVentas : d.totalVentasMes)),
    fila('Porcentaje aplicado', x => x ? porcentajeSiHayVentas(x) : ''),
    fila('Salario básico (65 %)', x => pesos((x ? x.devengado : d.totalMes).salarioBasico)),
    fila('Auxilio de transporte (20 %)', x => pesos((x ? x.devengado : d.totalMes).auxilioTransporte)),
    fila('Auxilio de alimentación (15 %)', x => pesos((x ? x.devengado : d.totalMes).auxilioAlimentacion)),
    fila('Total devengado', x => pesos((x ? x.devengado : d.totalMes).total), true)
  ].join('');

  formVenta.querySelectorAll('input, button').forEach(e => { e.disabled = !mesAbierto; });
  if (!mesAbierto) {
    mostrarMensaje(mensajeVenta, 'Este mes ya fue liquidado; no admite nuevas ventas.', 'info');
  } else if (mensajeVenta.classList.contains('mensaje--info')) {
    ocultarMensaje(mensajeVenta);
  }
}

// Una quincena sin ventas no tiene porcentaje aplicado: se muestra "—" en vez del 20 % del primer rango
const porcentajeSiHayVentas = q => (q.totalVentas > 0 ? porcentaje(q.porcentaje) : '—');

function mostrarVentas(ventas) {
  $('tabla-ventas').innerHTML = ventas.length === 0
    ? '<tr><td colspan="4" class="vacio">No hay ventas registradas en este mes.</td></tr>'
    : ventas.map(v => `
        <tr>
          <td>${fecha(v.fecha)}</td>
          <td class="num">${pesos(v.valor)}</td>
          <td>${fechaHora(v.fechaRegistro)}</td>
          <td class="num">${mesAbierto
            ? `<button class="boton boton--peligro boton--chico" data-id="${v.id}" type="button">Eliminar</button>`
            : ''}</td>
        </tr>`).join('');
}

async function registrarVenta(evento) {
  evento.preventDefault();
  ocultarMensaje(mensajeVenta);

  const fechaVenta = formVenta.fecha.value;
  const valor = Number(formVenta.valor.value);
  if (!fechaVenta) return mostrarMensaje(mensajeVenta, 'Seleccione la fecha de la venta.');
  if (!(valor > 0)) return mostrarMensaje(mensajeVenta, 'Ingrese un valor mayor a cero.');

  const boton = $('btn-registrar');
  boton.disabled = true;
  try {
    await api('/api/ventas', { metodo: 'POST', cuerpo: { fecha: fechaVenta, valor } });
    mostrarMensaje(mensajeVenta, `Venta de ${pesos(valor)} registrada.`, 'exito');
    formVenta.valor.value = '';
    // Si la venta es de otro mes, mostrar ese mes para que se vea reflejada
    inputMes.value = fechaVenta.slice(0, 7);
    await cargar();
  } catch (error) {
    mostrarMensaje(mensajeVenta, error.message);
  } finally {
    boton.disabled = !mesAbierto;
  }
}

async function eliminarVenta(evento) {
  const boton = evento.target.closest('button[data-id]');
  if (!boton || !confirm('¿Eliminar esta venta?')) return;

  try {
    await api(`/api/ventas/${boton.dataset.id}`, { metodo: 'DELETE' });
    await cargar();
  } catch (error) {
    mostrarMensaje(mensajeGeneral, error.message);
  }
}

iniciar();
