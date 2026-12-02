import { api } from './api.js';
import { mostrarMensaje, ocultarMensaje } from './utilidades.js';

const form = document.getElementById('form-login');
const mensaje = document.getElementById('mensaje');
const boton = document.getElementById('btn-ingresar');

const paginaPorRol = rol => (rol === 'Admin' ? '/admin.html' : '/vendedor.html');

// Si ya hay sesión activa, ir directo a la pantalla que corresponde
api('/api/auth/me', { redirigirSiNoAutenticado: false })
  .then(usuario => { window.location.href = paginaPorRol(usuario.rol); })
  .catch(() => { /* sin sesión: mostrar el formulario */ });

form.addEventListener('submit', async evento => {
  evento.preventDefault();
  ocultarMensaje(mensaje);

  const usuario = form.usuario.value.trim();
  const clave = form.clave.value;
  if (!usuario || !clave) {
    mostrarMensaje(mensaje, 'Ingrese usuario y clave.');
    return;
  }

  boton.disabled = true;
  try {
    const cuenta = await api('/api/auth/login', { metodo: 'POST', cuerpo: { usuario, clave }, redirigirSiNoAutenticado: false });
    window.location.href = paginaPorRol(cuenta.rol);
  } catch (error) {
    mostrarMensaje(mensaje, error.message);
    form.clave.value = '';
    form.clave.focus();
  } finally {
    boton.disabled = false;
  }
});
