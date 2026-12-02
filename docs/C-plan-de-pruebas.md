# C) Plan de pruebas

**Objetivo:** asegurar que el sueldo de cada vendedor se calcula exactamente según la tabla de
porcentajes, que cada vendedor solo registra y consulta sus propias ventas, y que al cerrar el mes
la nómina recibe los valores correctos.

## 1. Pruebas unitarias (automáticas)

Validan la regla de negocio sin base de datos:

- Ejemplo del enunciado: ventas de $2.500.000 → 24 % → $600.000 = $390.000 básico + $120.000 transporte + $90.000 alimentación.
- Límites de cada rango: $1.000.000 → 20 % y $1.000.001 → 22 %, y así con todos los rangos, además de valores con centavos.
- Los tres conceptos (65/20/15) siempre suman exactamente el total devengado.
- Cambio de quincena: el día 15 cae en la 1ª quincena y el día 16 en la 2ª.

## 2. Pruebas de integración (automáticas)

Ejercitan la API y la base de datos juntas:

- No se aceptan ventas con valor cero o negativo, con fecha futura ni en un mes ya cerrado.
- Sin sesión la API responde 401, y un vendedor que intenta una función de administrador recibe 403.
- Flujo completo: registrar ventas → consultar devengado → cerrar el mes → generar el archivo de nómina con valores exactos.
- Si el envío a nómina falla, el mes queda cerrado y se puede reintentar.

## 3. Pruebas funcionales (manuales)

Se recorre la aplicación con los dos roles:

- **Vendedor:** registra una venta y ve su devengado actualizado de inmediato.
- **Administrador:** crea y desactiva vendedores, cierra el mes y descarga el archivo de nómina.
- Se verifican los mensajes de error y que un mes liquidado ya no permita cambios.

## 4. Pruebas de rendimiento y seguridad

- **Rendimiento:** 100 vendedores registrando ventas al mismo tiempo (con k6 o JMeter). Meta: respuestas en menos de 1 segundo, y cierre mensual en segundos.
- **Seguridad:** contraseñas cifradas, límite de intentos de ingreso, sesión segura y protección contra inyección SQL y XSS.

## 5. Pruebas de aceptación

El área de nómina compara, para una muestra de vendedores, el cálculo hecho en Excel contra el
archivo que genera el sistema. Si coinciden, se aprueba la salida a producción.

---

**Evidencia:** 51 pruebas automáticas en el proyecto `NominaVentas.Tests`; se ejecutan con `dotnet test`.
