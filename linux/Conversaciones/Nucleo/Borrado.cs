using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Conversaciones.Nucleo;

public sealed record Rastro(string Ruta, string Nombre, long Bytes);

/// <summary>Borrar una charla del disco. No hay papelera: despues no se puede retomar.</summary>
public static class Borrado
{
    /// <summary>Lo que hay en disco de esa charla: el transcript y la carpeta con sus adjuntos.</summary>
    public static IReadOnlyList<Rastro> Rastros(Charla c)
    {
        if (!Guid.TryParseExact(c.Sesion, "D", out _))
            throw new DatoInvalido($"El id de la sesión no tiene forma de uuid, no borro nada: \"{c.Sesion}\".");
        if (c.Ruta is not null) return En(Path.GetDirectoryName(c.Ruta)!, c.Sesion).ToList();
        return Directory.Exists(Transcripts.RaizProyectos)
            ? Directory.EnumerateDirectories(Transcripts.RaizProyectos).SelectMany(d => En(d, c.Sesion)).ToList()
            : [];
    }

    private static IEnumerable<Rastro> En(string carpeta, string sesion) =>
        new[] { Path.Combine(carpeta, sesion + ".jsonl"), Path.Combine(carpeta, sesion) }
            .Where(Path.Exists).Select(r => new Rastro(r, Path.GetFileName(r), Pesar(r)));

    /// <summary>Borra las charlas y sus entradas en el panel. Devuelve por que quedaron las que quedaron.</summary>
    public static IReadOnlyList<(Charla Charla, string Motivo)> Borrar(IReadOnlyList<Charla> charlas)
    {
        if (charlas.Any(c => c.Conv is not null)) Respaldar();
        var quedaron = new List<(Charla, string)>();
        foreach (var c in charlas)
        {
            try { BorrarUna(c); }
            catch (Exception ex) when (ex is DatoInvalido or IOException or UnauthorizedAccessException)
            {
                quedaron.Add((c, ex.Message));
            }
        }
        return quedaron;
    }

    private static void BorrarUna(Charla c)
    {
        BorrarDelDisco(c);
        try { if (c.Conv is not null) Datos.QuitarSinRespaldo(c.Conv.Id); }
        catch (SqliteException ex)
        {
            throw new DatoInvalido("La charla se borró, pero su tarjeta no salió. Quitala con la ✕. " + ex.Message, ex);
        }
    }

    // El transcript va ultimo: mientras exista, la charla se puede retomar.
    private static void BorrarDelDisco(Charla c)
    {
        if (Sesiones.PuedeEstarAbierta(c.Sesion))
            throw new DatoInvalido("La charla está abierta en una terminal. Cerrala y probá de nuevo.");
        foreach (var r in Rastros(c).OrderBy(r => r.Nombre.EndsWith(".jsonl"))) Eliminar(r);
        if (Rastros(c with { Ruta = null }).Count > 0) return;
        foreach (var extension in new[] { ".json", ".avisada", ".nueva" })
            if (Directory.Exists(Estados.Dir)) File.Delete(Estados.Archivo(c.Sesion, extension));
    }

    private static void Respaldar()
    {
        try { Datos.Respaldar(); }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            throw new DatoInvalido("No borré nada, porque no pude hacer el respaldo del panel: " + ex.Message, ex);
        }
    }

    public static string Tamano(long bytes) => bytes switch
    {
        >= 1 << 20 => (bytes / 1048576.0).ToString("0.#", CultureInfo.InvariantCulture) + " MB",
        >= 1 << 10 => (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB",
        _ => bytes + " B"
    };

    private static void Eliminar(Rastro r)
    {
        try
        {
            if (File.Exists(r.Ruta) || new FileInfo(r.Ruta).LinkTarget is not null) File.Delete(r.Ruta);
            else Directory.Delete(r.Ruta, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DatoInvalido("No pude borrar la charla. Se puede retomar, pero quizás sin sus adjuntos. " + ex.Message, ex);
        }
    }

    private static long Pesar(string ruta) => File.Exists(ruta)
        ? new FileInfo(ruta).Length
        : new DirectoryInfo(ruta).EnumerateFiles("*", new EnumerationOptions
        {
            RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint
        }).Sum(f => f.Length);
}
