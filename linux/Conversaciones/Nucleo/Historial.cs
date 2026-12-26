using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Conversaciones.Nucleo;

/// <summary>Una charla de las que hay en disco, este o no en el panel. Sin Ruta, vale por todas sus copias.</summary>
public sealed record Charla(string Sesion, string Cwd, string? Nombre, long Bytes, DateTime Fecha, Conversacion? Conv)
{
    public string? Ruta { get; init; }

    /// <summary>Si tiene algun mensaje: abrir Claude Code y salir tambien deja un archivo.</summary>
    public bool Escrita { get; init; } = true;

    public string Titulo => Nombre ?? $"(sin nombre)  {Sesion[..8]}";
}

public enum OrdenHistorial { Fecha, Tamano }

public static class Historial
{
    private const int LineasDeArranque = 400;

    private static readonly ConcurrentDictionary<string, (string Sello, string Cwd, string? Nombre, bool Escrita)> Vistas = new();

    public static IReadOnlyList<Charla> Leer()
    {
        var guardadas = Guardadas();
        return Transcripts.Todos()
            .Where(f => Guid.TryParseExact(Path.GetFileNameWithoutExtension(f.Name), "D", out _))
            .Select(f => Armar(f, guardadas)).OfType<Charla>().ToList();
    }

    /// <summary>Las mismas charlas con su tarjeta y su tamaño de ahora, para confirmar sobre lo que hay.</summary>
    public static IReadOnlyList<Charla> AlDia(IReadOnlyList<Charla> charlas)
    {
        var guardadas = Guardadas();
        return charlas.Select(c => c with
        {
            Conv = Suya(c.Sesion, c.Ruta, guardadas), Bytes = Borrado.Rastros(c).Sum(r => r.Bytes)
        }).ToList();
    }

    private static Dictionary<string, Conversacion> Guardadas() =>
        Datos.Conversaciones().Concat(Datos.Conversaciones(archivadas: true))
            .GroupBy(c => c.Sesion).ToDictionary(g => g.Key, g => g.First());

    // Si hay varias copias del transcript, la tarjeta es de la que esta en su carpeta.
    private static Conversacion? Suya(string sesion, string? ruta, IReadOnlyDictionary<string, Conversacion> guardadas)
    {
        if (guardadas.GetValueOrDefault(sesion) is not { } conv) return null;
        return ruta is null || (Transcripts.RutaTranscript(conv.Cwd, sesion) ?? ruta) == ruta ? conv : null;
    }

    public static IReadOnlyList<Charla> Ver(IReadOnlyList<Charla> charlas, string filtro, OrdenHistorial orden)
    {
        var texto = filtro.Trim();
        var quedan = charlas.Where(c =>
            c.Titulo.Contains(texto, StringComparison.CurrentCultureIgnoreCase) ||
            c.Cwd.Contains(texto, StringComparison.CurrentCultureIgnoreCase));
        return (orden == OrdenHistorial.Tamano
            ? quedan.OrderByDescending(c => c.Bytes)
            : quedan.OrderByDescending(c => c.Fecha)).ToList();
    }

    private static Charla? Armar(FileInfo f, IReadOnlyDictionary<string, Conversacion> guardadas)
    {
        var sesion = Path.GetFileNameWithoutExtension(f.Name);
        try
        {
            var (cwd, nombre, escrita) = Mirar(f);
            var conv = Suya(sesion, f.FullName, guardadas);
            var charla = new Charla(sesion, cwd, conv?.Titulo ?? Estados.Leer(sesion)?.Nombre ?? nombre, 0, f.LastWriteTime, conv)
            {
                Ruta = f.FullName, Escrita = escrita
            };
            return charla with { Bytes = Borrado.Rastros(charla).Sum(r => r.Bytes) };
        }
        // Se pudo haber borrado mientras se leia.
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static (string Cwd, string? Nombre, bool Escrita) Mirar(FileInfo f)
    {
        var sello = $"{f.LastWriteTimeUtc.Ticks}|{f.Length}";
        if (Vistas.TryGetValue(f.FullName, out var vista) && vista.Sello == sello) return (vista.Cwd, vista.Nombre, vista.Escrita);
        var carpeta = f.Directory!.Name;
        var cwd = Transcripts.CwdDe(f.FullName, carpeta, LineasDeArranque) ?? carpeta;
        var nombre = Guardado.NombreEn(f.FullName);
        var escrita = File.ReadLines(f.FullName).Any(Nuevas.EsMensaje);
        Vistas[f.FullName] = (sello, cwd, nombre, escrita);
        return (cwd, nombre, escrita);
    }
}
