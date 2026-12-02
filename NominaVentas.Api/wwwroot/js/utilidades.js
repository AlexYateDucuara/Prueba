const formatoPesos = new Intl.NumberFormat('es-CO', {
  style: 'currency', currency: 'COP', minimumFractionDigits: 0, maximumFractionDigits: 2
});

export const pesos = valor => formatoPesos.format(valor ?? 0);

export const porcentaje = valor => `${Number(valor ?? 0).toLocaleString('es-CO')} %`;

/** "2026-12-02" -> "02/12/2026" sin pasar por Date (evita corrimientos de zona horaria). */
export const fecha = texto => {
  const [a, m, d] = texto.split('-');
  return `${d}/${m}/${a}`;
};

export const fechaHora = texto => texto ? new Date(texto).toLocaleString('es-CO') : '—';

const MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio',
  'agosto', 'septiembre', 'octubre', 'noviembre', 'diciembre'];
export const nombreMes = (anio, mes) => `${MESES[mes - 1]} de ${anio}`;

/** Fecha local del navegador en formato yyyy-mm-dd. */
export const hoyIso = () => {
  const h = new Date();
  return `${h.getFullYear()}-${String(h.getMonth() + 1).padStart(2, '0')}-${String(h.getDate()).padStart(2, '0')}`;
};

export const mesActualIso = () => hoyIso().slice(0, 7);

/** "2026-12" -> { anio: 2026, mes: 12 } */
export const leerMes = valor => {
  const [anio, mes] = valor.split('-').map(Number);
  return { anio, mes };
};

/** Escapa texto antes de insertarlo como HTML (evita XSS con nombres de vendedores). */
export const escapar = texto => String(texto ?? '').replace(/[&<>"']/g, c =>
  ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

export const etiquetaEstado = estado => {
  const textos = { ABIERTO: 'Abierto', CERRADO: 'Cerrado', INTEGRADO: 'Enviado a nómina' };
  return `<span class="etiqueta etiqueta--${estado.toLowerCase()}">${textos[estado] ?? estado}</span>`;
};

export function mostrarMensaje(elemento, texto, tipo = 'error') {
  elemento.textContent = texto;
  elemento.className = `mensaje mensaje--${tipo}`;
  elemento.hidden = false;
}

export function ocultarMensaje(elemento) {
  elemento.hidden = true;
}

export function filasRangos(rangos) {
  return rangos.map((r, i) => `
    <tr>
      <td class="num">${pesos(r.montoDesde)}</td>
      <td class="num">${i === rangos.length - 1 ? 'En adelante' : pesos(r.montoHasta)}</td>
      <td class="num">${porcentaje(r.porcentaje)}</td>
    </tr>`).join('');
}
