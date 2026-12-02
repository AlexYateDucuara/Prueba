# Nómina de Ventas

Aplicación web para que los vendedores reporten sus ventas diarias, consulten en línea cuánto
llevan devengado y para que, al terminar el mes, el sistema liquide el sueldo y lo envíe a nómina.

- **Backend:** C# · ASP.NET Core 10 (API con controladores) · Entity Framework Core
- **Base de datos:** PostgreSQL
- **Frontend:** HTML, CSS y JavaScript (sin frameworks), servido por la misma aplicación
- **Pruebas:** xUnit (unitarias, de servicios y de integración de la API)

## Entregables de la prueba

| Punto | Dónde está |
|---|---|
| **A)** Modelo entidad-relación | [`docs/A-modelo-entidad-relacion.md`](docs/A-modelo-entidad-relacion.md) y [`database/script-postgresql.sql`](database/script-postgresql.sql) |
| **B)** Aplicación web | Proyecto `NominaVentas.Api` (API + pantallas en `wwwroot`) |
| **C)** Plan de pruebas | [`docs/C-plan-de-pruebas.md`](docs/C-plan-de-pruebas.md) y proyecto `NominaVentas.Tests` |

## Reglas de negocio implementadas

1. El sueldo se liquida **por quincena** (días 1–15 y 16–fin de mes) aplicando a las ventas de esa quincena el porcentaje de la tabla:

   | Ventas desde | Hasta | % |
   |---|---|---|
   | $0 | $1.000.000 | 20 |
   | $1.000.001 | $2.000.000 | 22 |
   | $2.000.001 | $2.500.000 | 24 |
   | $2.500.001 | $3.500.000 | 26 |
   | $3.500.001 | $4.500.000 | 27 |
   | $4.500.001 | en adelante | 29 |

2. El devengado se divide en **65 % salario básico, 20 % auxilio de transporte y 15 % auxilio de alimentación**.
   Ejemplo del enunciado: $2.500.000 → 24 % → $600.000 = $390.000 + $120.000 + $90.000 (cubierto por pruebas).
3. Los vendedores reportan sus ventas y ven su devengado **al instante**, además de cuánto les falta para el siguiente porcentaje.
4. Al terminar el mes, una **tarea automática** (1 día de gracia, configurable) liquida a todos los vendedores,
   guarda el resultado y lo **envía al sistema de nómina**. El administrador también puede cerrarlo manualmente.
5. Un mes liquidado ya no admite ventas nuevas ni cambios.

**Integración con nómina:** la interfaz `INominaIntegracion` deja hoy un archivo CSV en la carpeta
`integracion-nomina/`. Si la organización expone una API o una base de datos de nómina, basta con crear otra
implementación de esa interfaz y registrarla en `Program.cs`, sin tocar el resto del sistema.

## Cómo ejecutarlo (Windows)

### Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download) (`dotnet --list-sdks` debe mostrar una versión 10.x)
- PostgreSQL 14 o superior en `localhost:5432`

### 1. Configurar la conexión (la clave no se guarda en el código)

```powershell
cd NominaVentas.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=nomina_ventas;Username=postgres;Password=SU_CLAVE"
cd ..
```

No hace falta crear la base de datos ni las tablas: la aplicación las crea al arrancar (migraciones de EF Core).

### 2. Ejecutar

```powershell
dotnet run --project NominaVentas.Api
```

Abrir **http://localhost:5036**.

### 3. Usuarios de demostración (solo en ambiente de desarrollo)

| Rol | Usuario | Clave |
|---|---|---|
| Administrador | `admin` | `Admin123*` |
| Vendedor (Gabriel Vargas) | `1010101010` | `Vendedor123*` |
| Otros vendedores | `1020202020` … `1050505050` | `Vendedor123*` |

Se cargan ventas de ejemplo del mes anterior y del actual. En la primera quincena del mes anterior,
Gabriel Vargas vendió $2.500.000, igual que en el ejemplo del enunciado.

### 4. Pruebas

```powershell
dotnet test
```

## Estructura del proyecto

```
NominaVentas.Api/
├── Domain/                 Reglas de negocio puras (sin base de datos)
│   ├── Entities/           Vendedor, Venta, RangoComision, PeriodoNomina, Liquidacion, Usuario
│   ├── Enums/
│   └── Calculos/           CalculadoraSalario, Quincena, DistribucionSalario
├── Application/            Casos de uso: servicios, DTOs y excepciones de negocio
│   ├── Ventas/  Liquidaciones/  Vendedores/  Auth/  Nomina/  Common/
├── Infrastructure/         Detalles técnicos
│   ├── Data/               DbContext, configuraciones Fluent API, migraciones, datos iniciales
│   ├── Integracion/        Envío a nómina (CSV)
│   └── Tareas/             Cierre mensual automático (BackgroundService)
├── Api/                    Manejo global de errores, extensiones
├── Controllers/            Endpoints REST
└── wwwroot/                Pantallas HTML, CSS y JS
NominaVentas.Tests/         Pruebas unitarias, de servicios y de API
database/                   Script SQL de PostgreSQL
docs/                       Modelo entidad-relación y plan de pruebas
```

## API

| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | `/api/auth/login` | — | Iniciar sesión |
| POST | `/api/auth/logout` | Todos | Cerrar sesión |
| GET | `/api/auth/me` | Todos | Usuario actual |
| GET | `/api/rangos` | Todos | Tabla de porcentajes |
| GET | `/api/ventas?anio=&mes=` | Vendedor | Mis ventas del mes |
| POST | `/api/ventas` | Vendedor | Registrar venta |
| DELETE | `/api/ventas/{id}` | Vendedor | Eliminar venta (mes abierto) |
| GET | `/api/devengado?anio=&mes=` | Vendedor | Mi devengado por quincena |
| GET | `/api/vendedores` | Admin | Listar vendedores |
| POST | `/api/vendedores` | Admin | Crear vendedor |
| PATCH | `/api/vendedores/{id}/estado` | Admin | Activar o desactivar |
| PUT | `/api/vendedores/{id}/clave` | Admin | Cambiar clave |
| GET | `/api/nomina/periodos` | Admin | Historial de cierres |
| GET | `/api/nomina/{anio}/{mes}` | Admin | Resumen a pagar por vendedor |
| POST | `/api/nomina/{anio}/{mes}/cerrar` | Admin | Cerrar el mes y enviar a nómina |
| POST | `/api/nomina/{anio}/{mes}/integrar` | Admin | Reintentar el envío a nómina |
| GET | `/api/nomina/{anio}/{mes}/csv` | Admin | Descargar el archivo de nómina |

En desarrollo, el documento OpenAPI está en `/openapi/v1.json`.

## Buenas prácticas aplicadas

- Capas separadas (dominio, aplicación, infraestructura y API) e inyección de dependencias con interfaces.
- Lógica de negocio pura y cubierta por pruebas; sin números mágicos (constantes con nombre).
- Configuración de EF Core con Fluent API, migraciones, índices y restricciones en la base de datos.
- Valores monetarios con `decimal` y `numeric(15,2)`; nunca `double`.
- Errores de negocio con códigos HTTP correctos (400/404/409) en formato ProblemDetails, y manejo global de errores inesperados.
- Seguridad: autenticación por cookie segura, roles, hash de contraseñas, límite de intentos de ingreso y secretos fuera del código.
- Operaciones asíncronas con `CancellationToken` y consultas de solo lectura con `AsNoTracking`.
