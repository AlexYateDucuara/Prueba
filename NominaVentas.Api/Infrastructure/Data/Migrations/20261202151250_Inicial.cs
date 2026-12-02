using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NominaVentas.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "periodos_nomina",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    anio = table.Column<int>(type: "integer", nullable: false),
                    mes = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    fecha_cierre = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_integracion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    referencia_integracion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_periodos_nomina", x => x.id);
                    table.CheckConstraint("ck_periodos_nomina_mes", "mes BETWEEN 1 AND 12");
                });

            migrationBuilder.CreateTable(
                name: "rangos_comision",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    monto_desde = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    monto_hasta = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    porcentaje = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rangos_comision", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vendedores",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    documento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vendedores", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "liquidaciones",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    periodo_id = table.Column<int>(type: "integer", nullable: false),
                    vendedor_id = table.Column<int>(type: "integer", nullable: false),
                    quincena = table.Column<int>(type: "integer", nullable: false),
                    total_ventas = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    porcentaje = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    salario_basico = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    auxilio_transporte = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    auxilio_alimentacion = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    total_devengado = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_liquidaciones", x => x.id);
                    table.CheckConstraint("ck_liquidaciones_quincena", "quincena IN (1, 2)");
                    table.ForeignKey(
                        name: "fk_liquidaciones_periodos_nomina_periodo_id",
                        column: x => x.periodo_id,
                        principalTable: "periodos_nomina",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_liquidaciones_vendedores_vendedor_id",
                        column: x => x.vendedor_id,
                        principalTable: "vendedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre_usuario = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    clave_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    vendedor_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuarios", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuarios_vendedores_vendedor_id",
                        column: x => x.vendedor_id,
                        principalTable: "vendedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ventas",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    vendedor_id = table.Column<int>(type: "integer", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    valor = table.Column<decimal>(type: "numeric(15,2)", precision: 15, scale: 2, nullable: false),
                    fecha_registro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ventas", x => x.id);
                    table.CheckConstraint("ck_ventas_valor", "valor > 0");
                    table.ForeignKey(
                        name: "fk_ventas_vendedores_vendedor_id",
                        column: x => x.vendedor_id,
                        principalTable: "vendedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "rangos_comision",
                columns: new[] { "id", "monto_desde", "monto_hasta", "porcentaje" },
                values: new object[,]
                {
                    { 1, 0m, 1000000m, 20m },
                    { 2, 1000001m, 2000000m, 22m },
                    { 3, 2000001m, 2500000m, 24m },
                    { 4, 2500001m, 3500000m, 26m },
                    { 5, 3500001m, 4500000m, 27m },
                    { 6, 4500001m, 99999999999m, 29m }
                });

            migrationBuilder.CreateIndex(
                name: "ix_liquidaciones_periodo_id_vendedor_id_quincena",
                table: "liquidaciones",
                columns: new[] { "periodo_id", "vendedor_id", "quincena" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_liquidaciones_vendedor_id",
                table: "liquidaciones",
                column: "vendedor_id");

            migrationBuilder.CreateIndex(
                name: "ix_periodos_nomina_anio_mes",
                table: "periodos_nomina",
                columns: new[] { "anio", "mes" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_nombre_usuario",
                table: "usuarios",
                column: "nombre_usuario",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_vendedor_id",
                table: "usuarios",
                column: "vendedor_id");

            migrationBuilder.CreateIndex(
                name: "ix_vendedores_documento",
                table: "vendedores",
                column: "documento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ventas_vendedor_id_fecha",
                table: "ventas",
                columns: new[] { "vendedor_id", "fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "liquidaciones");

            migrationBuilder.DropTable(
                name: "rangos_comision");

            migrationBuilder.DropTable(
                name: "usuarios");

            migrationBuilder.DropTable(
                name: "ventas");

            migrationBuilder.DropTable(
                name: "periodos_nomina");

            migrationBuilder.DropTable(
                name: "vendedores");
        }
    }
}
