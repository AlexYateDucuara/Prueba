using System.Globalization;
using System.Text;
using NominaVentas.Api.Application.Liquidaciones;

namespace NominaVentas.Api.Application.Nomina;

/// <summary>Formato del archivo que recibe el sistema de nómina.</summary>
public static class NominaCsv
{
    private const char Separador = ';';

    public static string NombreArchivo(int anio, int mes) => $"nomina-ventas-{anio}-{mes:00}.csv";

    public static byte[] Generar(ResumenNominaResponse resumen)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(Separador,
            "anio", "mes", "documento", "nombre", "total_ventas",
            "salario_basico", "auxilio_transporte", "auxilio_alimentacion", "total_pagar"));

        foreach (var v in resumen.Vendedores)
        {
            sb.AppendLine(string.Join(Separador,
                resumen.Anio.ToString(CultureInfo.InvariantCulture),
                resumen.Mes.ToString(CultureInfo.InvariantCulture),
                Escapar(v.Documento),
                Escapar(v.Nombre),
                Numero(v.TotalVentas),
                Numero(v.Pagar.SalarioBasico),
                Numero(v.Pagar.AuxilioTransporte),
                Numero(v.Pagar.AuxilioAlimentacion),
                Numero(v.Pagar.Total)));
        }

        // UTF-8 con BOM para que Excel muestre bien las tildes
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Numero(decimal valor) => valor.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Escapar(string texto) =>
        texto.IndexOfAny([Separador, '"', '\n', '\r']) >= 0
            ? $"\"{texto.Replace("\"", "\"\"")}\""
            : texto;
}
