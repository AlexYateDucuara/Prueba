// Cliente HTTP común: envía JSON, muestra los mensajes de error del servidor
// (ProblemDetails) y regresa al login si la sesión expiró.

export class ErrorApi extends Error {
  constructor(mensaje, estado) {
    super(mensaje);
    this.estado = estado;
  }
}

export async function api(ruta, { metodo = 'GET', cuerpo, redirigirSiNoAutenticado = true } = {}) {
  const respuesta = await fetch(ruta, {
    method: metodo,
    headers: cuerpo !== undefined ? { 'Content-Type': 'application/json' } : {},
    body: cuerpo !== undefined ? JSON.stringify(cuerpo) : undefined,
    credentials: 'same-origin'
  });

  if (respuesta.status === 401 && redirigirSiNoAutenticado) {
    window.location.href = '/';
    throw new ErrorApi('La sesión expiró.', 401);
  }

  if (!respuesta.ok) {
    let mensaje = 'No se pudo completar la operación.';
    try {
      const problema = await respuesta.json();
      mensaje = problema.title ?? mensaje;
      if (problema.errors) mensaje = Object.values(problema.errors).flat().join(' ');
    } catch { /* respuesta sin cuerpo */ }
    if (respuesta.status === 429) mensaje = 'Demasiados intentos. Espere un minuto.';
    throw new ErrorApi(mensaje, respuesta.status);
  }

  return respuesta.status === 204 ? null : respuesta.json();
}

/** Verifica la sesión y el rol; si no corresponde, regresa al login. */
export async function exigirSesion(rol) {
  try {
    const usuario = await api('/api/auth/me');
    if (usuario.rol !== rol) {
      window.location.href = '/';
      return null;
    }
    return usuario;
  } catch {
    window.location.href = '/';
    return null;
  }
}

export async function cerrarSesion() {
  try { await api('/api/auth/logout', { metodo: 'POST' }); } finally { window.location.href = '/'; }
}
