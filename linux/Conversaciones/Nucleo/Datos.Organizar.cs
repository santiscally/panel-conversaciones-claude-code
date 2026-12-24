using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Conversaciones.Nucleo;

/// <summary>Algo que el usuario puede entender y corregir. El mensaje se muestra tal cual.</summary>
public sealed class DatoInvalido(string mensaje, Exception? causa = null) : Exception(mensaje, causa);

public sealed record EtiquetaConUsos(Etiqueta Etiqueta, int Usos);

public static partial class Datos
{
    public const int LargoDeEtiqueta = 24;

    private const int RestriccionUnica = 2067;

    public static void Ordenar(IReadOnlyList<string> ids) => EnLote(ids
        .Select((id, i) => ("UPDATE conversacion SET orden = $1 WHERE id = $2", new object[] { i + 1, id })).ToArray());

    public static void Archivar(string id, bool archivada) =>
        EnLote(("UPDATE conversacion SET archivada = $1 WHERE id = $2", [archivada ? 1 : 0, id]));

    /// <summary>Saca la entrada del panel. La charla en disco no se toca.</summary>
    public static void Quitar(string id)
    {
        Respaldar();
        QuitarSinRespaldo(id);
    }

    internal static void QuitarSinRespaldo(string id) => EnLote(
        ("DELETE FROM tag WHERE conversacion_id = $1", [id]),
        ("DELETE FROM conversacion_etiqueta WHERE conversacion_id = $1", [id]),
        ("DELETE FROM conversacion WHERE id = $1", [id]));

    public static List<EtiquetaConUsos> Etiquetas()
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT e.id, e.nombre, e.color, COUNT(ce.conversacion_id)
            FROM etiqueta e LEFT JOIN conversacion_etiqueta ce ON ce.etiqueta_id = e.id
            GROUP BY e.id, e.nombre, e.color ORDER BY e.id
            """;
        using var r = cmd.ExecuteReader();
        var lista = new List<EtiquetaConUsos>();
        while (r.Read()) lista.Add(new EtiquetaConUsos(new Etiqueta(r.GetInt64(0), r.GetString(1), r.GetString(2)), r.GetInt32(3)));
        return lista;
    }

    public static long CrearEtiqueta(string nombre, string color)
    {
        nombre = NombreDeEtiqueta(nombre);
        SinRepetir(nombre, () => EnLote(("INSERT INTO etiqueta (nombre, color) VALUES ($1, $2)", [nombre, color])));
        return Etiquetas().Single(e => e.Etiqueta.Nombre == nombre).Etiqueta.Id;
    }

    public static void CambiarEtiqueta(long id, string nombre, string color)
    {
        nombre = NombreDeEtiqueta(nombre);
        SinRepetir(nombre, () => EnLote(("UPDATE etiqueta SET nombre = $1, color = $2 WHERE id = $3", [nombre, color, id])));
    }

    public static void BorrarEtiqueta(long id)
    {
        Respaldar();
        EnLote(
            ("DELETE FROM conversacion_etiqueta WHERE etiqueta_id = $1", [id]),
            ("DELETE FROM etiqueta WHERE id = $1", [id]));
    }

    public static void PonerEtiquetas(string conversacion, IEnumerable<long> etiquetas) => EnLote(etiquetas
        .Select(e => ("""
                      INSERT OR IGNORE INTO conversacion_etiqueta (conversacion_id, etiqueta_id)
                      SELECT $1, id FROM etiqueta WHERE id = $2
                      """, new object[] { conversacion, e }))
        .Prepend(("DELETE FROM conversacion_etiqueta WHERE conversacion_id = $1", [conversacion])).ToArray());

    private static string NombreDeEtiqueta(string nombre)
    {
        nombre = nombre.Trim();
        if (nombre.Length == 0) throw new DatoInvalido("La etiqueta necesita un nombre.");
        return nombre.Length <= LargoDeEtiqueta
            ? nombre
            : throw new DatoInvalido($"El nombre de la etiqueta no puede pasar de {LargoDeEtiqueta} caracteres.");
    }

    private static void SinRepetir(string nombre, Action escribir)
    {
        try { escribir(); }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == RestriccionUnica)
        {
            throw new DatoInvalido($"Ya existe una etiqueta \"{nombre}\".", ex);
        }
    }

    // VACUUM INTO y no copiar el archivo: con WAL, lo ultimo que se escribio puede no estar en el .db.
    internal static void Respaldar()
    {
        var destino = Ruta + ".bak";
        File.Delete(destino + ".tmp");
        using (var db = Abrir())
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "VACUUM INTO $1";
            cmd.Parameters.AddWithValue("$1", destino + ".tmp");
            cmd.ExecuteNonQuery();
        }
        File.Move(destino + ".tmp", destino, true);
    }

    private static void EnLote(params (string Sql, object[] Valores)[] sentencias)
    {
        using var db = Abrir();
        using var tx = db.BeginTransaction();
        foreach (var (sql, valores) in sentencias)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            for (var i = 0; i < valores.Length; i++) cmd.Parameters.AddWithValue("$" + (i + 1), valores[i]);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }
}
