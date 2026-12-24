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
    /// <summary>Lo que hay en disco de esa sesion: el transcript y la carpeta con sus adjuntos.</summary>
    public static IReadOnlyList<Rastro> Rastros(string sesion)
    {
        if (!Guid.TryParseExact(sesion, "D", out _))
            throw new DatoInvalido($"El id de la sesión no tiene forma de uuid, no borro nada: \"{sesion}\".");
        if (!Directory.Exists(Transcripts.RaizProyectos)) return [];
        return Directory.EnumerateDirectories(Transcripts.RaizProyectos)
            .SelectMany(d => new[] { Path.Combine(d, sesion + ".jsonl"), Path.Combine(d, sesion) })
            .Where(Path.Exists)
            .Select(r => new Rastro(r, Path.GetFileName(r), Pesar(r)))
            .ToList();
    }

    /// <summary>Borra la charla y su entrada en el panel.</summary>
    public static void Borrar(Conversacion c)
    {
        try { Datos.Respaldar(); }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            throw new DatoInvalido("No borré nada, porque no pude hacer el respaldo del panel: " + ex.Message, ex);
        }
        BorrarSesion(c.Sesion);
        try { Datos.QuitarSinRespaldo(c.Id); }
        catch (SqliteException ex)
        {
            throw new DatoInvalido("La charla se borró, pero su tarjeta no salió. Quitala con la ✕. " + ex.Message, ex);
        }
    }

    /// <summary>El transcript se borra ultimo: mientras exista, la charla se puede retomar.</summary>
    public static void BorrarSesion(string sesion)
    {
        if (Sesiones.PuedeEstarAbierta(sesion))
            throw new DatoInvalido("La charla está abierta en una terminal. Cerrala y probá de nuevo.");
        foreach (var r in Rastros(sesion).OrderBy(r => r.Nombre.EndsWith(".jsonl"))) Eliminar(r);
        foreach (var extension in new[] { ".json", ".avisada", ".nueva" })
            if (Directory.Exists(Estados.Dir)) File.Delete(Estados.Archivo(sesion, extension));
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
