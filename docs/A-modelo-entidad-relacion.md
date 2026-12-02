# A) Modelo entidad-relación

Sistema de información para registrar las ventas de los vendedores y generar su sueldo
(quincenal, liquidado y enviado a nómina al terminar cada mes).

## Diagrama

```mermaid
erDiagram
    VENDEDORES ||--o{ VENTAS : "registra"
    VENDEDORES ||--o{ LIQUIDACIONES : "recibe"
    VENDEDORES |o--o| USUARIOS : "ingresa con"
    PERIODOS_NOMINA ||--|{ LIQUIDACIONES : "contiene"

    VENDEDORES {
        int id PK
        varchar documento UK "usuario de ingreso"
        varchar nombre
        boolean activo
    }
    USUARIOS {
        int id PK
        varchar nombre_usuario UK
        varchar clave_hash "PBKDF2, nunca texto plano"
        varchar rol "ADMIN | VENDEDOR"
        int vendedor_id FK "null para el administrador"
    }
    VENTAS {
        int id PK
        int vendedor_id FK
        date fecha
        numeric valor "mayor a 0"
        timestamptz fecha_registro
    }
    RANGOS_COMISION {
        int id PK
        numeric monto_desde
        numeric monto_hasta
        numeric porcentaje
    }
    PERIODOS_NOMINA {
        int id PK
        int anio UK "único con mes"
        int mes UK
        varchar estado "CERRADO | INTEGRADO"
        timestamptz fecha_cierre
        timestamptz fecha_integracion
        varchar referencia_integracion
    }
    LIQUIDACIONES {
        int id PK
        int periodo_id FK
        int vendedor_id FK
        int quincena "1 o 2"
        numeric total_ventas
        numeric porcentaje
        numeric salario_basico "65 %"
        numeric auxilio_transporte "20 %"
        numeric auxilio_alimentacion "15 %"
        numeric total_devengado
    }
```

`RANGOS_COMISION` es una tabla de parámetros: no tiene llave foránea, pero el sistema la lee para calcular cada liquidación.

## Entidades

| Tabla | Para qué sirve |
|---|---|
| `vendedores` | Los ~100 vendedores que cobran por comisión. `activo` permite retirarlos sin borrar su historial. |
| `usuarios` | Credenciales de ingreso. Un vendedor tiene un usuario (su documento); el administrador no tiene vendedor asociado. |
| `ventas` | Ventas que cada vendedor reporta a diario. |
| `rangos_comision` | Tabla de porcentajes del enunciado (20 % a 29 %). Se puede cambiar sin tocar el código. |
| `periodos_nomina` | Un registro por mes liquidado. Si el mes no tiene registro, sigue abierto y admite ventas. |
| `liquidaciones` | Sueldo de cada vendedor por quincena. Guarda el porcentaje aplicado y el valor de cada concepto (histórico inmutable). |

## Relaciones

- **Vendedor 1 — N Ventas**: un vendedor registra muchas ventas; cada venta pertenece a un vendedor.
- **Vendedor 1 — N Liquidaciones**: cada mes se generan 2 liquidaciones (una por quincena) por vendedor.
- **Periodo 1 — N Liquidaciones**: un mes cerrado agrupa las liquidaciones de todos los vendedores.
- **Vendedor 1 — 0..1 Usuario**: cada vendedor tiene sus credenciales.

## Reglas garantizadas por la base de datos

- `ventas.valor > 0` (restricción CHECK).
- `vendedores.documento` y `usuarios.nombre_usuario` son únicos.
- Un mes solo se puede cerrar una vez: índice único `(anio, mes)`.
- Un vendedor tiene una sola liquidación por quincena y mes: índice único `(periodo_id, vendedor_id, quincena)`.
- No se puede borrar un vendedor con ventas o liquidaciones (`ON DELETE RESTRICT`); para retirarlo se marca `activo = false`.
- Índice `(vendedor_id, fecha)` en ventas: consultas rápidas del devengado de un vendedor en un mes.

## ¿Por qué se guarda la liquidación y no solo se calcula?

Mientras el mes está abierto, el devengado se **calcula en línea** a partir de las ventas.
Al cerrar el mes, el resultado se **guarda** en `liquidaciones` con el porcentaje aplicado.
Así, si mañana cambia la tabla de porcentajes, lo que ya se pagó no cambia (auditoría).

El script completo para PostgreSQL está en [`database/script-postgresql.sql`](../database/script-postgresql.sql).
