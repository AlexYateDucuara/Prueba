# C) Plan de pruebas

1. **Pruebas unitarias:** verificar el cálculo del sueldo. Ejemplo del enunciado ($2.500.000 → 24 % → $600.000 = $390.000 + $120.000 + $90.000), límites de cada rango de la tabla y que los tres conceptos sumen el total.
2. **Pruebas de integración:** probar la API con la base de datos: rechazo de ventas inválidas (valor ≤ 0, fecha futura, mes cerrado), permisos por rol y flujo completo (registrar ventas → consultar devengado → cerrar el mes → enviar a nómina).
3. **Pruebas funcionales:** recorrer la aplicación como vendedor y como administrador, validando pantallas y mensajes.
4. **Pruebas de rendimiento y seguridad:** 100 vendedores registrando ventas al tiempo; contraseñas cifradas y acceso restringido por rol.
5. **Pruebas de aceptación:** el área de nómina compara un mes calculado en Excel contra el archivo que genera el sistema.

Las pruebas 1 y 2 están automatizadas (51 pruebas en `NominaVentas.Tests`, se ejecutan con `dotnet test`).
