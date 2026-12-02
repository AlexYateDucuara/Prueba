# C) Plan de pruebas

Objetivo: asegurar que el sueldo de cada vendedor se calcula exactamente según la tabla de
porcentajes, que solo cada vendedor puede ver y registrar sus ventas, y que la nómina recibe
los valores correctos al terminar el mes.

## 1. Pruebas unitarias (automatizadas, xUnit)

Verifican la regla de negocio de forma aislada, sin base de datos.
Archivo: `NominaVentas.Tests/Domain/CalculadoraSalarioTests.cs`.

| Caso | Entrada | Resultado esperado |
|---|---|---|
| Ejemplo del enunciado | Ventas $2.500.000 | 24 % = $600.000 → básico $390.000, transporte $120.000, alimentación $90.000 |
| Límites de cada rango | $1.000.000 / $1.000.001, $2.000.000 / $2.000.001, … | 20 % / 22 %, 22 % / 24 %, … |
| Valores con centavos | $1.000.000,50 | 22 % (no queda en el hueco entre rangos) |
| Sin ventas | $0 | 20 %, devengado $0 |
| Por encima del tope | $150.000.000.000 | 29 % |
| Redondeo | Valores con centavos | Básico + transporte + alimentación = total exacto |
| Datos inválidos | Ventas negativas, sin rangos | Error controlado |
| Quincenas | Día 15 / día 16, febrero bisiesto | 1ª / 2ª quincena, fin de mes correcto |

## 2. Pruebas de servicios (automatizadas, base en memoria)

Archivos: `NominaVentas.Tests/Servicios/*.cs`. Usan un reloj con fecha fija para probar reglas de fechas.

- **Registro de ventas**: válida se guarda; valor 0, negativo, con más de 2 decimales o mayor al máximo se rechaza; fecha futura se rechaza; mes ya liquidado se rechaza.
- **Aislamiento**: un vendedor no puede listar ni borrar ventas de otro.
- **Devengado**: se calcula por quincena (día 15 en la 1ª, día 16 en la 2ª) y se muestra cuánto falta para el siguiente porcentaje.
- **Cierre de mes**: no se puede cerrar un mes en curso ni cerrarlo dos veces; incluye a vendedores activos y a inactivos que tuvieron ventas; lo liquidado no cambia si luego se modifican los porcentajes.
- **Integración con nómina**: si el sistema de nómina falla, el mes queda `CERRADO` y se puede reintentar hasta quedar `INTEGRADO`.
- **Cierre automático**: respeta los días de gracia configurados.

## 3. Pruebas de integración de la API (automatizadas)

Archivo: `NominaVentas.Tests/Api/FlujoCompletoApiTests.cs`. Levantan la aplicación completa con `WebApplicationFactory`.

- **Seguridad**: sin sesión → 401; vendedor intentando funciones de administrador → 403; clave errada → 401; vendedor inactivo no puede ingresar.
- **Flujo completo**: el vendedor registra ventas → consulta su devengado ($600.000) → el administrador cierra el mes → el estado queda `INTEGRADO` → el mes no admite más ventas → el CSV de nómina trae los valores exactos.
- **Errores**: las validaciones devuelven mensajes claros (ProblemDetails).

Ejecutar todas las pruebas automatizadas:

```powershell
dotnet test
```

## 4. Pruebas funcionales (manuales, con la aplicación corriendo)

| # | Rol | Pasos | Resultado esperado |
|---|---|---|---|
| F1 | Vendedor | Ingresar con documento y clave | Ve su pantalla, no la del administrador |
| F2 | Vendedor | Registrar una venta del día | Aparece en la lista y el devengado se actualiza al instante |
| F3 | Vendedor | Registrar con valor vacío, 0 o fecha futura | Mensaje de error, no se guarda |
| F4 | Vendedor | Consultar un mes ya liquidado | Ve los valores liquidados y no puede registrar ni borrar |
| F5 | Admin | Crear vendedor con documento repetido | Mensaje "Ya existe un vendedor con ese documento" |
| F6 | Admin | Desactivar un vendedor | El vendedor ya no puede ingresar |
| F7 | Admin | Ver un mes en curso | Vista previa con estado "Abierto" |
| F8 | Admin | Cerrar el mes anterior | Estado "Enviado a nómina", aparece en el historial y se genera el CSV |
| F9 | Admin | Descargar CSV y abrirlo en Excel | Tildes correctas y totales iguales a la pantalla |

## 5. Pruebas de rendimiento

Con 100 vendedores y unas 30 ventas diarias por vendedor (≈ 90.000 ventas al mes):

- Registro de ventas con 100 usuarios simultáneos (herramienta sugerida: k6 o JMeter). Meta: < 500 ms por petición.
- Consulta del devengado. Meta: < 300 ms. La suma se hace en la base de datos y existe el índice `(vendedor_id, fecha)`.
- Cierre mensual de los 100 vendedores. Meta: < 10 s.

## 6. Pruebas de seguridad

- Contraseñas guardadas con hash (PBKDF2); nunca en texto plano.
- La cookie de sesión es `HttpOnly` y `SameSite=Strict` (protección contra robo de sesión y CSRF).
- Límite de 10 intentos de ingreso por minuto por IP (fuerza bruta).
- El id del vendedor siempre se toma de la sesión, no de la petición: no se puede reportar ventas a nombre de otro.
- Consultas parametrizadas con Entity Framework (sin inyección SQL).
- Los nombres se escapan antes de mostrarlos en pantalla (sin XSS).

## 7. Pruebas de aceptación con el cliente

Antes de salir a producción, el área de nómina toma un mes real, calcula el sueldo de una
muestra de vendedores en Excel con la tabla de porcentajes y lo compara con el archivo
que genera el sistema. Si todo coincide, se aprueba la salida.
