import { api, exigirSesion, cerrarSesion } from './api.js';
import {
  pesos, fechaHora, mesActualIso, leerMes, nombreMes, escapar,
  etiquetaEstado, mostrarMensaje, ocultarMensaje, filasRangos
} from './utilidades.js';

const $ = id => document.getElementById(id);
const inputMes = $('mes');
const mensajeGeneral = $('mensaje-general');

async function iniciar() {
  const usuario = await exigirSesion('Admin');
  if (!usuario) return;

  $('nombre-usuario').textContent = usuario.nombre;
  $('btn-salir').addEventListener('click', cerrarSesion);

  document.querySelectorAll('.pestana').forEach(p => p.addEventListener('click', () => cambiarPestana(p)));

  inputMes.value = mesActualIso();
  inputMes.addEventListener('change', cargarNomina);
  $('btn-cerrar').addEventListener('click', cerrarMes);
  $('btn-integrar').addEventListener('click', reintentarIntegracion);

  $('form-vendedor').addEventListener('submit', crearVendedor);
  $('tabla-vendedores').addEventListener('click', accionVendedor);

  api('/api/rangos').then(r => { $('tabla-rangos').innerHTML = filasRangos(r); });
  await Promise.all([cargarNomina(), cargarPeriodos(), cargarVendedores()]);
}

function cambiarPestana(pestana) {
  document.querySelectorAll('.pestana').forEach(p => {
    const activa = p === pestana;
    p.setAttribute('aria-selected', String(activa));
    $(p.dataset.panel).hidden = !activa;
  });
  ocultarMensaje(mensajeGeneral);
}

// ------------------------------------------------------------------ nómina

async function cargarNomina() {
  if (!inputMes.value) return;
  ocultarMensaje(mensajeGeneral);
  const { anio, mes } = leerMes(inputMes.value);

  try {
    mostrarResumen(await api(`/api/nomina/${anio}/${mes}`));
  } catch (error) {
    mostrarMensaje(mensajeGeneral, error.message);
  }
}

function mostrarResumen(r) {
  $('estado').innerHTML = etiquetaEstado(r.estado);
  $('btn-cerrar').hidden = r.estado !== 'ABIERTO';
  $('btn-integrar').hidden = r.estado !== 'CERRADO';
  $('btn-csv').href = `/api/nomina/${r.anio}/${r.mes}/csv`;

  $('info-periodo').textContent = r.estado === 'ABIERTO'
    ? `Vista previa de ${nombreMes(r.anio, r.mes)}: los valores cambian mientras los vendedores registren ventas.`
    : `Cerrado el ${fechaHora(r.fechaCierre)}` +
      (r.fechaIntegracion ? ` · Enviado a nómina el ${fechaHora(r.fechaIntegracion)} (${r.referenciaIntegracion})` : ' · Pendiente de envío a nómina');

  $('t-vendedores').textContent = r.vendedores.length;
  $('t-ventas').textContent = pesos(r.totalVentas);
  $('t-pagar').textContent = pesos(r.totales.total);

  $('tabla-nomina').innerHTML = r.vendedores.length === 0
    ? '<tr><td colspan="9" class="vacio">No hay vendedores para este mes.</td></tr>'
    : r.vendedores.map(v => `
        <tr>
          <td>${escapar(v.documento)}</td>
          <td>${escapar(v.nombre)}</td>
          <td class="num">${pesos(v.totalVentas)}</td>
          <td class="num">${pesos(v.devengadoQuincena1)}</td>
          <td class="num">${pesos(v.devengadoQuincena2)}</td>
          <td class="num">${pesos(v.pagar.salarioBasico)}</td>
          <td class="num">${pesos(v.pagar.auxilioTransporte)}</td>
          <td class="num">${pesos(v.pagar.auxilioAlimentacion)}</td>
          <td class="num"><strong>${pesos(v.pagar.total)}</strong></td>
        </tr>`).join('');

  const t = r.totales;
  $('pie-nomina').innerHTML = `
    <tr>
      <td colspan="2">Totales</td>
      <td class="num">${pesos(r.totalVentas)}</td>
      <td class="num">${pesos(r.vendedores.reduce((s, v) => s + v.devengadoQuincena1, 0))}</td>
      <td class="num">${pesos(r.vendedores.reduce((s, v) => s + v.devengadoQuincena2, 0))}</td>
      <td class="num">${pesos(t.salarioBasico)}</td>
      <td class="num">${pesos(t.auxilioTransporte)}</td>
      <td class="num">${pesos(t.auxilioAlimentacion)}</td>
      <td class="num">${pesos(t.total)}</td>
    </tr>`;
}

async function cargarPeriodos() {
  const periodos = await api('/api/nomina/periodos');
  $('tabla-periodos').innerHTML = periodos.length === 0
    ? '<tr><td colspan="5" class="vacio">Aún no se ha cerrado ningún mes.</td></tr>'
    : periodos.map(p => `
        <tr>
          <td>${nombreMes(p.anio, p.mes)}</td>
          <td>${etiquetaEstado(p.estado)}</td>
          <td>${fechaHora(p.fechaCierre)}</td>
          <td>${fechaHora(p.fechaIntegracion)}</td>
          <td>${escapar(p.referenciaIntegracion ?? '—')}</td>
        </tr>`).join('');
}

async function cerrarMes() {
  const { anio, mes } = leerMes(inputMes.value);
  if (!confirm(`¿Cerrar ${nombreMes(anio, mes)}?\n\nSe guardará la liquidación de todos los vendedores, ` +
    'se enviará a nómina y no se podrán registrar más ventas en ese mes.')) return;

  await ejecutar($('btn-cerrar'), async () => {
    mostrarResumen(await api(`/api/nomina/${anio}/${mes}/cerrar`, { metodo: 'POST' }));
    mostrarMensaje(mensajeGeneral, `Mes ${nombreMes(anio, mes)} cerrado y enviado a nómina.`, 'exito');
    await cargarPeriodos();
  });
}

async function reintentarIntegracion() {
  const { anio, mes } = leerMes(inputMes.value);
  await ejecutar($('btn-integrar'), async () => {
    mostrarResumen(await api(`/api/nomina/${anio}/${mes}/integrar`, { metodo: 'POST' }));
    mostrarMensaje(mensajeGeneral, 'Valores enviados a nómina.', 'exito');
    await cargarPeriodos();
  });
}

async function ejecutar(boton, accion) {
  boton.disabled = true;
  ocultarMensaje(mensajeGeneral);
  try {
    await accion();
  } catch (error) {
    mostrarMensaje(mensajeGeneral, error.message);
  } finally {
    boton.disabled = false;
  }
}

// ------------------------------------------------------------------ vendedores

async function cargarVendedores() {
  const vendedores = await api('/api/vendedores');
  $('cantidad-vendedores').textContent = vendedores.length;
  $('tabla-vendedores').innerHTML = vendedores.length === 0
    ? '<tr><td colspan="4" class="vacio">No hay vendedores registrados.</td></tr>'
    : vendedores.map(v => `
        <tr>
          <td>${escapar(v.documento)}</td>
          <td>${escapar(v.nombre)}</td>
          <td>${v.activo
            ? '<span class="etiqueta etiqueta--integrado">Activo</span>'
            : '<span class="etiqueta etiqueta--inactivo">Inactivo</span>'}</td>
          <td class="num">
            <button class="boton boton--secundario boton--chico" type="button" data-accion="clave" data-id="${v.id}">Cambiar clave</button>
            <button class="boton ${v.activo ? 'boton--peligro' : 'boton--secundario'} boton--chico" type="button"
                    data-accion="estado" data-id="${v.id}" data-activo="${!v.activo}">${v.activo ? 'Desactivar' : 'Activar'}</button>
          </td>
        </tr>`).join('');
}

async function crearVendedor(evento) {
  evento.preventDefault();
  const form = evento.target;
  const mensaje = $('mensaje-vendedor');
  ocultarMensaje(mensaje);

  const datos = { documento: form.documento.value.trim(), nombre: form.nombre.value.trim(), clave: form.clave.value };
  if (!/^\d{5,20}$/.test(datos.documento)) return mostrarMensaje(mensaje, 'El documento debe tener entre 5 y 20 dígitos.');
  if (datos.nombre.length < 3) return mostrarMensaje(mensaje, 'Ingrese el nombre completo.');
  if (datos.clave.length < 8) return mostrarMensaje(mensaje, 'La clave debe tener al menos 8 caracteres.');

  try {
    const vendedor = await api('/api/vendedores', { metodo: 'POST', cuerpo: datos });
    mostrarMensaje(mensaje, `Vendedor ${vendedor.nombre} creado. Usuario: ${vendedor.documento}`, 'exito');
    form.reset();
    await cargarVendedores();
  } catch (error) {
    mostrarMensaje(mensaje, error.message);
  }
}

async function accionVendedor(evento) {
  const boton = evento.target.closest('button[data-accion]');
  if (!boton) return;
  const id = boton.dataset.id;

  try {
    if (boton.dataset.accion === 'estado') {
      await api(`/api/vendedores/${id}/estado`, { metodo: 'PATCH', cuerpo: { activo: boton.dataset.activo === 'true' } });
      await cargarVendedores();
    } else {
      const clave = prompt('Nueva clave (mínimo 8 caracteres):');
      if (clave === null) return;
      await api(`/api/vendedores/${id}/clave`, { metodo: 'PUT', cuerpo: { clave } });
      mostrarMensaje(mensajeGeneral, 'Clave actualizada.', 'exito');
    }
  } catch (error) {
    mostrarMensaje(mensajeGeneral, error.message);
  }
}

iniciar();
